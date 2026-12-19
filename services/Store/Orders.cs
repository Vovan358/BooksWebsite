using Microsoft.Data.SqlClient;

internal sealed class Orders(StoreDb db, Catalog catalog, Dependencies deps)
{
    private IQueryable<Order> Full=>db.Orders.AsNoTracking().Include(x=>x.Items).ThenInclude(i=>i.Book);
    private static OrderResponse Replay(Order order,byte[] fingerprint)
    {
        Require(order.Fingerprint.SequenceEqual(fingerprint),409,"IDEMPOTENCY_CONFLICT","Ключ уже использован для другого заказа.");
        return order.View();
    }
    public async Task<(int Status,OrderResponse Response)> Create(int actor,CreateOrderRequest input)
    {
        var address=input.DeliveryAddress.Trim();
        Require(input.IdempotencyKey!=Guid.Empty && address.Length>0 && input.Items.All(i=>i!=null && i.BookId>0));
        var lines=input.Items.GroupBy(i=>i.BookId).OrderBy(g=>g.Key)
            .Select(g=>new {BookId=g.Key,Quantity=g.Sum(i=>i.Quantity)}).ToArray();
        Require(lines.All(x=>x.Quantity is >=1 and <=100000));
        var fingerprint=SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {address,lines}));
        var previous=Full.Where(o=>o.UserId==actor && o.IdempotencyKey==input.IdempotencyKey);
        if(await previous.SingleOrDefaultAsync() is Order existing) return (200,Replay(existing,fingerprint));
        var order=new Order {UserId=actor,DeliveryAddress=address,IdempotencyKey=input.IdempotencyKey,Fingerprint=fingerprint};
        await using var tx=await db.Database.BeginTransactionAsync();
        try
        {
            // Reserve the unique user/key pair before touching stock.
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            var ids=lines.Select(x=>x.BookId).ToArray();
            var books=await db.Books.Where(b=>ids.Contains(b.Id)&&b.DeletedAt==null&&!b.IsHidden).ToDictionaryAsync(b=>b.Id);
            foreach(var item in lines)
            {
                if(!books.TryGetValue(item.BookId,out var book))
                    throw new Failure(409,"BOOK_UNAVAILABLE","Книга недоступна для покупки.");
                Require(book.Stock>=item.Quantity,409,"INSUFFICIENT_STOCK","Недостаточно экземпляров.");
                book.Stock-=item.Quantity;
                order.TotalPrice=checked(order.TotalPrice+book.Price*item.Quantity);
                order.Items.Add(new OrderItem {Book=book,BookId=book.Id,Quantity=item.Quantity,PriceAtMoment=book.Price});
            }
            db.Emit(order.Id,actor,order.Date,new OrderCreated {OrderId=order.Id,UserId=actor,OrderedAt=order.Date,
                TotalPrice=order.TotalPrice,BooksCount=lines.Sum(i=>i.Quantity)},order.StatisticsEventId);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            Telemetry.Ordered();
        }
        catch(DbUpdateException e) when(e.InnerException is SqlException {Number:2601 or 2627})
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (200,Replay(await previous.SingleAsync(),fingerprint));
        }
        await catalog.Invalidate();
        return (201,order.View());
    }
    public async Task<OrderResponse[]> History(int id,int? actor,bool admin,bool mine=false)
    {
        Require(id>0);
        var privileged=admin||actor==id;
        if(!mine)
        {
            var access=await deps.Access(id);
            Require(access.Exists,404,"USER_NOT_FOUND","Профиль не найден.");
            Require(privileged||access.ShowOrderHistory,403,"PRIVATE_SECTION","История скрыта.");
        }
        var rows=await Full.Where(x=>x.UserId==id).OrderByDescending(x=>x.Date).ThenBy(x=>x.Id).ToListAsync();
        return rows.Select(o=>o.View(privileged)).ToArray();
    }
    public async Task<Page<OrderResponse>> List(ListQuery q)
    {
        Require(q.SortBy is "" or "date" or "itemsCount" or "totalPrice");
        var rows=Full;
        if(!string.IsNullOrWhiteSpace(q.Search))
        {
            Require(q.Search.Trim().Length<=64);
            var ids=await deps.Search(q.Search.Trim());
            rows=rows.Where(o=>ids.Contains(o.UserId));
        }
        var sorted=q.SortBy switch {
            "" or "date"=>q.Descending?rows.OrderByDescending(x=>x.Date):rows.OrderBy(x=>x.Date),
            "itemsCount"=>q.Descending?rows.OrderByDescending(x=>x.Items.Sum(i=>i.Quantity)):rows.OrderBy(x=>x.Items.Sum(i=>i.Quantity)),
            "totalPrice"=>q.Descending?rows.OrderByDescending(x=>x.TotalPrice):rows.OrderBy(x=>x.TotalPrice),
            _=>throw new Failure(400,"VALIDATION_ERROR","Недопустимая сортировка.")
        };
        var page=Slice((await sorted.ThenBy(x=>x.Id).ToListAsync()).Select(x=>x.View()),q);
        if(page.Items.Count>0)
        {
            var users=(await deps.Users(page.Items.Select(x=>x.UserId).Distinct())).ToDictionary(x=>x.UserId);
            foreach(var row in page.Items)
                if(users.TryGetValue(row.UserId,out var user))
                {
                    row.Username=user.Username;
                    row.ProfileAvailable=user.ProfileAvailable;
                }
        }
        return page;
    }
}
