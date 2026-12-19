using StackExchange.Redis;

internal sealed class Catalog(StoreDb db,Dependencies deps,IConnectionMultiplexer cache,ILogger<Catalog> log)
{
    private const string Key="store:catalog:base:v1";
    public async Task Invalidate()
    {
        try { await cache.GetDatabase().KeyDeleteAsync(Key); }
        catch(RedisException) { log.LogWarning("Catalog invalidation deferred to TTL"); }
    }

    private async Task<List<BookResponse>> Load(IEnumerable<Book> books)
    {
        var list=books.ToList();
        var ids=list.Select(b=>b.Id).ToArray();
        var sold=await db.OrderItems.Where(i=>ids.Contains(i.BookId)).GroupBy(i=>i.BookId)
            .Select(g=>new {Id=g.Key,Total=g.Sum(i=>(long)i.Quantity)}).ToDictionaryAsync(x=>x.Id,x=>x.Total);
        return list.Select(b=>new BookResponse {Book=b.View(),Available=b.Stock>0,SoldCount=sold.GetValueOrDefault(b.Id)}).ToList();
    }

    private async Task<List<BookResponse>> Social(List<BookResponse> list)
    {
        try
        {
            foreach(var group in list.Chunk(200))
            {
                var stats=(await deps.Social(group.Select(x=>x.Book.Id))).ToDictionary(x=>x.BookId);
                foreach(var item in group)
                {
                    item.Social=stats.GetValueOrDefault(item.Book.Id);
                    item.SocialAvailable=item.Social!=null;
                }
            }
        }
        catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException)
        { log.LogWarning("Social information unavailable"); }
        return list;
    }
    public async Task<List<BookResponse>> All()
    {
        List<BookResponse>? list=null;
        try
        {
            var raw=await cache.GetDatabase().StringGetAsync(Key);
            if(raw.HasValue) list=JsonSerializer.Deserialize<List<BookResponse>>(raw.ToString());
        }
        catch(Exception e) when(e is RedisException or JsonException) {log.LogWarning("Catalog cache miss after error");}
        if(list==null)
        {
            list=await Load(await db.Books.AsNoTracking().Where(b=>!b.IsHidden && b.DeletedAt==null)
                .OrderByDescending(b=>b.CreatedAt).ThenByDescending(b=>b.Id).ToListAsync());
            try { await cache.GetDatabase().StringSetAsync(Key,JsonSerializer.Serialize(list),TimeSpan.FromSeconds(30)); }
            catch(RedisException) {log.LogWarning("Catalog cache write failed");}
        }
        return await Social(list);
    }
    private static Failure Missing()=>new(404,"BOOK_NOT_FOUND","Книга не найдена.");
    public async Task<BookResponse> One(int id)
    {
        Require(id>0);
        var book=await db.Books.SingleOrDefaultAsync(b=>b.Id==id && !b.IsHidden && b.DeletedAt==null)??throw Missing();
        return (await Social(await Load([book]))).Single();
    }
    public async Task<Page<BookResponse>> List(ListQuery q)
    {
        var books=db.Books.AsNoTracking().Where(b=>b.DeletedAt==null);
        if(!string.IsNullOrWhiteSpace(q.Search))
        {
            var term=q.Search.Trim();
            books=books.Where(b=>b.Title.Contains(term)||b.Author.Contains(term));
        }
        var sorted=q.SortBy switch {
            "" or "title"=>q.Descending?books.OrderByDescending(x=>x.Title):books.OrderBy(x=>x.Title),
            "price"=>q.Descending?books.OrderByDescending(x=>x.Price):books.OrderBy(x=>x.Price),
            "stock"=>q.Descending?books.OrderByDescending(x=>x.Stock):books.OrderBy(x=>x.Stock),
            "createdAt"=>q.Descending?books.OrderByDescending(x=>x.CreatedAt):books.OrderBy(x=>x.CreatedAt),
            _=>throw new Failure(400,"VALIDATION_ERROR","Недопустимая сортировка.")
        };
        var page=Slice(await sorted.ThenBy(x=>x.Id).ToListAsync(),q);
        return new() {PageNumber=q.PageNumber,PageSize=q.PageSize,TotalItems=page.TotalItems,Items=await Social(await Load(page.Items))};
    }
    private async Task<Book> Existing(int id,byte[]? version)
    {
        Require(id>0 && version?.Length==8);
        var book=await db.Books.SingleOrDefaultAsync(b=>b.Id==id && b.DeletedAt==null)??throw Missing();
        if(!book.RowVersion.SequenceEqual(version!)) Conflict();
        return book;
    }
    public async Task<BookResponse> Save(int? id,BookUpsertRequest input)
    {
        Require(!string.IsNullOrWhiteSpace(input.Title) && !string.IsNullOrWhiteSpace(input.Author)
            && Encoding.UTF8.GetByteCount(input.ImageUrl)<=2097152 && (id!=null || input.RowVersion==null));
        var book=id==null?new Book():await Existing(id.Value,input.RowVersion);
        if(id==null) db.Books.Add(book);
        book.Title=input.Title.Trim();
        book.Author=input.Author.Trim();
        book.Price=input.Price;
        book.Stock=input.Stock;
        book.Description=input.Description;
        book.ImageUrl=input.ImageUrl;
        book.IsHidden=input.IsHidden;
        await db.SaveChangesAsync();
        await Invalidate();
        return (await Social(await Load([book]))).Single();
    }
    public async Task Hide(int id,bool hidden,byte[] version)
    {
        (await Existing(id,version)).IsHidden=hidden;
        await db.SaveChangesAsync();
        await Invalidate();
    }
    public async Task<MutationReceipt> Delete(int id,byte[] version,int actor)
    {
        var book=await Existing(id,version);
        Require(!await db.OrderItems.AnyAsync(i=>i.BookId==id),409,"BOOK_HAS_ORDERS","Книга есть в заказах. Скройте её из продажи.");
        var now=DateTime.UtcNow;
        book.DeletedAt=now;
        var eventId=db.Emit(id,actor,now,new BookDeleted {BookId=id,DeletedAt=now});
        await db.SaveChangesAsync();
        await Invalidate();
        return new() {EventIds=[eventId]};
    }
    public async Task<object> Lookup(int[] ids)
    {
        Require(ids.Length is >0 and <=200 && ids.All(x=>x>0));
        return (await db.Books.Where(b=>ids.Contains(b.Id)).ToListAsync()).Select(b=>b.View());
    }
}
