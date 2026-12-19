internal sealed class Community(SocialDb db,DirectoryClient directory)
{
    private IQueryable<Review> Full=>db.Comments.Include(r=>r.Votes).Include(r=>r.Reports).AsSplitQuery();
    private async Task<Dictionary<int,BookLookupResponse>> Books(IEnumerable<int> ids)
    {
        var books=new Dictionary<int,BookLookupResponse>();
        foreach(var group in ids.Distinct().Chunk(200))
            foreach(var b in await directory.Read<BookLookupResponse[]>("store","books?"+DirectoryClient.Ids(group)))
                if(!b.IsDeleted) books[b.Id]=b;
        return books;
    }
    private static void Exists(bool ok)=>Require(ok,404,"BOOK_NOT_FOUND","Книга не найдена.");
    private async Task Check(int id)
    {
        Require(id>0);
        Exists((await Books([id])).ContainsKey(id));
    }
    public async Task<BookSocialSummary[]> Summary(int[] ids)
    {
        Require(ids.Length is >0 and <=200 && ids.All(x=>x>0));
        var scores=(await db.Comments.Where(x=>ids.Contains(x.BookId)).Select(x=>new{x.BookId,x.Rating}).ToListAsync()).ToLookup(x=>x.BookId);
        var favs=(await db.FavoriteBooks.Where(x=>ids.Contains(x.BookId)).Select(x=>x.BookId).ToListAsync()).ToLookup(x=>x);
        return ids.Distinct().Select(id=>new BookSocialSummary{BookId=id,CommentsCount=scores[id].Count(),
            AverageRating=scores[id].Average(x=>(double?)x.Rating),FavoritesCount=favs[id].Count()}).ToArray();
    }
    public async Task<ReviewResponse[]> Reviews(int id,int actor)
    {
        await Check(id);
        var rows=await Full.Where(r=>r.BookId==id).OrderByDescending(r=>r.CreatedAt).ThenBy(r=>r.Id).ToArrayAsync();
        var people=await directory.People(rows.Select(x=>x.UserId));
        return rows.Select(r=>r.View(actor,people.GetValueOrDefault(r.UserId)?.ProfileAvailable==true)).ToArray();
    }
    public async Task<ReviewMutationResponse> Add(CreateReviewRequest input,int actor)
    {
        await Check(input.BookId);
        var author=(await directory.People([actor]))[actor];
        await using var tx=await db.Database.BeginTransactionAsync();
        Exists(!(await db.Lock(input.BookId)).Deleted);
        Require(!await db.Comments.AnyAsync(x=>x.UserId==actor && x.BookId==input.BookId),409,"REVIEW_EXISTS","Вы уже оставили отзыв.");
        var review=new Review {BookId=input.BookId,UserId=actor,Author=author.Username,Rating=input.Rating,Text=input.Text.Trim()};
        db.Comments.Add(review);
        await db.SaveChangesAsync();
        var eventId=db.Change(review,actor,false);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(){Review=review.View(actor,true),StatisticsEventId=eventId};
    }
    private async Task<Review> Find(int id)
    {
        Require(id>0);
        return await Full.SingleOrDefaultAsync(x=>x.Id==id)??throw new Failure(404,"REVIEW_NOT_FOUND","Отзыв не найден.");
    }
    public async Task<ReviewResponse> React(int id,int actor,short? value)
    {
        Require(value is null or 1 or -1);
        var initial=await db.Comments.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id)??throw new Failure(404,"REVIEW_NOT_FOUND","Отзыв не найден.");
        Require(initial.UserId!=actor,409,"OWN_REVIEW_ACTION","Нельзя реагировать на собственный отзыв.");
        await Check(initial.BookId);
        var author=(await directory.People([initial.UserId])).GetValueOrDefault(initial.UserId);
        await using var tx=await db.Database.BeginTransactionAsync();
        Exists(!(await db.Lock(initial.BookId)).Deleted);
        var review=await Find(id);
        if(value==null)
        {
            if(!review.Reports.Any(x=>x.UserId==actor)) review.Reports.Add(new(){UserId=actor});
        }
        else
        {
            var vote=review.Votes.SingleOrDefault(x=>x.UserId==actor);
            if(vote==null) review.Votes.Add(new(){UserId=actor,Value=value.Value});
            else if(vote.Value==value) review.Votes.Remove(vote);
            else vote.Value=value.Value;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return review.View(actor,author?.ProfileAvailable==true);
    }
    public async Task<MutationReceipt> Delete(int id,int actor,bool admin)
    {
        var review=await Find(id);
        Require(admin||review.UserId==actor,403,"FORBIDDEN","Нет доступа.");
        db.Comments.Remove(review);
        var eventId=db.Change(review,actor,true);
        await db.SaveChangesAsync();
        return new(){EventIds=[eventId]};
    }
    public async Task<MutationReceipt> Clear(int id,int actor)
    {
        await Check(id);
        await using var tx=await db.Database.BeginTransactionAsync();
        Exists(!(await db.Lock(id)).Deleted);
        var result=await db.Clear(id,actor);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }
    public async Task Favorite(int id,int actor,bool add)
    {
        Require(id>0);
        if(!add)
        {
            await db.FavoriteBooks.Where(x=>x.BookId==id && x.UserId==actor).ExecuteDeleteAsync();
            return;
        }
        await Check(id);
        await using var tx=await db.Database.BeginTransactionAsync();
        Exists(!(await db.Lock(id)).Deleted);
        if(!await db.FavoriteBooks.AnyAsync(x=>x.BookId==id && x.UserId==actor))
            db.FavoriteBooks.Add(new(){BookId=id,UserId=actor});
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    public async Task<List<FavoriteResponse>> Favorites(int user)
    {
        var rows=await db.FavoriteBooks.Where(x=>x.UserId==user).OrderByDescending(x=>x.AddedAt).ThenBy(x=>x.BookId).ToListAsync();
        var books=await Books(rows.Select(x=>x.BookId));
        var result=new List<FavoriteResponse>();
        foreach(var group in rows.Where(x=>books.ContainsKey(x.BookId)).Chunk(200))
        {
            var scores=(await Summary(group.Select(x=>x.BookId).ToArray())).ToDictionary(x=>x.BookId);
            result.AddRange(group.Select(x=>new FavoriteResponse{Book=books[x.BookId],Social=scores[x.BookId],AddedAt=x.AddedAt}));
        }
        return result;
    }
    public async Task<Page<AdminReviewResponse>> List(ListQuery q,bool onlyReported,int actor)
    {
        Func<Review,long> key=q.SortBy switch {
            "" or "createdAt"=>x=>x.CreatedAt.Ticks,"rating"=>x=>x.Rating,"reportsCount"=>x=>x.Reports.Count,
            _=>throw new Failure(400,"VALIDATION_ERROR","Недопустимая сортировка.")};
        var query=Full.AsNoTracking();
        if(onlyReported) query=query.Where(x=>x.Reports.Any());
        if(!string.IsNullOrWhiteSpace(q.Search)) query=query.Where(x=>x.Text.Contains(q.Search)||x.Author.Contains(q.Search));
        var rows=await query.ToListAsync();
        var books=await Books(rows.Select(x=>x.BookId));
        var people=await directory.People(rows.Select(x=>x.UserId));
        var sorted=q.Descending?rows.OrderByDescending(key):rows.OrderBy(key);
        return Slice(sorted.ThenBy(x=>x.Id).Where(x=>books.ContainsKey(x.BookId)).Select(x=>new AdminReviewResponse {
            Review=x.View(actor,people.GetValueOrDefault(x.UserId)?.ProfileAvailable==true),BookTitle=books[x.BookId].Title}),q);
    }
}
