internal sealed class Book
{
    public int Id {get;set;}
    [MaxLength(300)] public string Title {get;set;}="";
    [MaxLength(200)] public string Author {get;set;}="";
    public long Price {get;set;}
    public int Stock {get;set;}
    [MaxLength(1000)] public string Description {get;set;}="";
    public string ImageUrl {get;set;}="";
    public DateTime CreatedAt {get;set;}=DateTime.UtcNow;
    public DateTime? DeletedAt {get;set;}
    public bool IsHidden {get;set;}
    [Timestamp] public byte[] RowVersion {get;set;}=[];
    public BookBaseResponse View()=>new() {Id=Id,Title=Title,Author=Author,Price=Price,Stock=Stock,Description=Description,
        ImageUrl=ImageUrl,CreatedAt=CreatedAt,IsHidden=IsHidden,IsDeleted=DeletedAt!=null,RowVersion=RowVersion};
}

[Index(nameof(UserId),nameof(IdempotencyKey),IsUnique=true)]
internal sealed class Order
{
    public int Id {get;set;}
    public int UserId {get;set;}
    public Guid IdempotencyKey {get;set;}
    [MaxLength(32)] public required byte[] Fingerprint {get;set;}
    public Guid StatisticsEventId {get;set;}=Guid.NewGuid();
    public DateTime Date {get;set;}=DateTime.UtcNow;
    [MaxLength(1000)] public required string DeliveryAddress {get;set;}
    public long TotalPrice {get;set;}
    public List<OrderItem> Items {get;set;}=[];
    public OrderResponse View(bool showAddress=true)=>new() {Id=Id,UserId=UserId,Date=Date,TotalPrice=TotalPrice,
        StatisticsEventId=StatisticsEventId,DeliveryAddress=showAddress?DeliveryAddress:null,
        Items=Items.OrderBy(i=>i.BookId).Select(i=>new OrderLineResponse { BookId=i.BookId,Quantity=i.Quantity,
            Title=i.Book.Title,Author=i.Book.Author,ImageUrl=i.Book.ImageUrl,PriceAtMoment=i.PriceAtMoment }).ToArray()};
}

[PrimaryKey(nameof(OrderId),nameof(BookId))]
internal sealed class OrderItem
{
    public int OrderId {get;set;}
    public int BookId {get;set;}
    public required Book Book {get;set;}
    public int Quantity {get;set;}
    public long PriceAtMoment {get;set;}
}

internal sealed class StoreDb(DbContextOptions<StoreDb> options):BusinessDb(options)
{
    public DbSet<Book> Books=>Set<Book>();
    public DbSet<Order> Orders=>Set<Order>();
    public DbSet<OrderItem> OrderItems=>Set<OrderItem>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Book>().ToTable(t=>t.HasCheckConstraint("CK_Book","Stock >= 0 AND Price >= 0"));
        b.Entity<OrderItem>().HasOne(i=>i.Book).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>().ToTable(t=>t.HasCheckConstraint("CK_Item","Quantity > 0 AND PriceAtMoment >= 0"));
    }
}

internal sealed record DirectoryUser(int UserId,string Username,bool ProfileAvailable);
internal sealed class Dependencies(IHttpClientFactory clients)
{
    private async Task<T> Read<T>(string host,string path)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,$"http://{host}:8080/internal/v1/{path}");
        request.Headers.Add("X-Service-Key",Secret("STORE_KEY"));
        using var http=clients.CreateClient("internal");
        using var result=await http.SendAsync(request);
        result.EnsureSuccessStatusCode();
        return await result.Content.ReadFromJsonAsync<T>()??throw new HttpRequestException();
    }
    public Task<ProfileAccessResponse> Access(int id)=>Read<ProfileAccessResponse>("identity",$"users/{id}/access");
    public Task<int[]> Search(string q)=>Read<int[]>("identity","users/search?search="+Uri.EscapeDataString(q));
    private static string Ids(IEnumerable<int> ids)=>string.Join("&",ids.Select(id=>"ids="+id));
    public Task<DirectoryUser[]> Users(IEnumerable<int> ids)=>Read<DirectoryUser[]>("identity","users?"+Ids(ids));
    public Task<BookSocialSummary[]> Social(IEnumerable<int> ids)=>Read<BookSocialSummary[]>("community","books/social-summary?"+Ids(ids));
}
