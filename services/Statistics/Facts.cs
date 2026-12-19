using System.Net.Http.Headers;

internal record Fact(Guid EventId,int Actor,string Type,int UserId,int EntityId,long Price,int Count,int Rating,long Version,bool Deleted);
internal sealed class Facts(IHttpClientFactory factory):IHandler
{
    private HttpClient Client()
    {
        var client=factory.CreateClient("influx");
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Token",Secret("INFLUX_TOKEN"));
        return client;
    }
    public async Task Handle(EventEnvelope<JsonElement> msg,CancellationToken ct)
    {
        var p=msg.Payload;
        var user=p.GetProperty("userId").GetInt32();
        if(user<=0) throw new InvalidDataException();
        string measurement,fields=$"user_id={user}i";
        if(msg.ActorUserId!=null) fields+=$",actor_user_id={msg.ActorUserId}i";
        switch(msg.EventType)
        {
            case "UserRegistered" or "UserDeleted":
                if(user!=msg.EntityId) throw new InvalidDataException();
                measurement=msg.EventType=="UserRegistered"?"user_registered":"user_deleted";
                break;
            case "OrderCreated":
                var order=p.Deserialize<OrderCreated>(JsonSerializerOptions.Web)!;
                if(order.OrderId!=msg.EntityId||order.TotalPrice<0||order.BooksCount<=0) throw new InvalidDataException();
                measurement="order_created";
                fields+=$",order_id={order.OrderId}i,total_price={order.TotalPrice}i,books_count={order.BooksCount}i";
                break;
            case "ReviewChanged":
                var review=p.Deserialize<ReviewChanged>(JsonSerializerOptions.Web)!;
                if(review.CommentId!=msg.EntityId||review.BookId<=0||review.Version<=0||review.Rating>10) throw new InvalidDataException();
                measurement="review_changed";
                fields+=$",comment_id={review.CommentId}i,book_id={review.BookId}i,rating={review.Rating}i,version={review.Version}i,is_deleted={review.IsDeleted.ToString().ToLowerInvariant()}";
                break;
            default: throw new InvalidDataException();
        }
        var time=new DateTimeOffset(msg.OccurredAt).ToUnixTimeMilliseconds();
        using var http=Client();
        using var data=new StringContent($"{measurement},event_id={msg.EventId:D} {fields} {time}");
        using var result=await http.PostAsync("write?org=books&bucket=books_stats&precision=ms",data,ct);
        result.EnsureSuccessStatusCode();
    }
    public async Task<List<Fact>> Read()
    {
        using var http=Client();
        const string query="""
            from(bucket:"books_stats")
              |> range(start:0)
              |> filter(fn:(r)=>contains(value:r._measurement,set:["user_registered","user_deleted","order_created","review_changed"]))
              |> pivot(rowKey:["_time","event_id"],columnKey:["_field"],valueColumn:"_value")
              |> group(columns:["_measurement"])
            """;
        using var result=await http.PostAsJsonAsync("query?org=books",new {query,dialect=new {annotations=Array.Empty<string>(),header=true}});
        result.EnsureSuccessStatusCode();
        // Only numeric fields, booleans, fixed identifiers, UUIDs and ISO times are returned.
        var facts=new List<Fact>();
        string[] columns=[];
        foreach(var line in (await result.Content.ReadAsStringAsync()).Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var cells=line.Trim().Split(',');
            if(cells.Length<3) continue;
            if(cells.Contains("_measurement")) {columns=cells;continue;}
            string Field(string key)=>Array.IndexOf(columns,key) is int i && i>=0 && i<cells.Length?cells[i]:"";
            long Value(string key)=>long.TryParse(Field(key),out var n)?n:0;
            var type=Field("_measurement");
            if(!Guid.TryParse(Field("event_id"),out var id)) throw new HttpRequestException("Invalid Influx result");
            var user=(int)Value("user_id");
            int entity=type switch {"order_created"=>(int)Value("order_id"),"review_changed"=>(int)Value("comment_id"),_=>user};
            facts.Add(new(id,(int)Value("actor_user_id"),type,user,entity,Value("total_price"),(int)Value("books_count"),
                (int)Value("rating"),Value("version"),Field("is_deleted")=="true"));
        }
        return facts;
    }
}

internal sealed class Totals(List<Fact> facts)
{
    public readonly Fact[] Orders=facts.Where(x=>x.Type=="order_created").DistinctBy(x=>x.EntityId).ToArray();
    public readonly Fact[] Reviews=facts.Where(x=>x.Type=="review_changed").GroupBy(x=>x.EntityId)
        .Select(g=>g.OrderByDescending(x=>x.Version).ThenByDescending(x=>x.Deleted).First()).Where(x=>!x.Deleted).ToArray();
    public readonly int[] Active=facts.Where(x=>x.Type=="user_registered").Select(x=>x.UserId)
        .Except(facts.Where(x=>x.Type=="user_deleted").Select(x=>x.UserId)).ToArray();
    public UserStatisticsResponse User(int id)
    {
        var orders=Orders.Where(x=>x.UserId==id).ToArray();
        return new(){UserId=id,BooksBought=orders.Sum(x=>(long)x.Count),MoneySpent=orders.Sum(x=>x.Price),
            OrdersCount=orders.Length,CommentsLeft=Reviews.Count(x=>x.UserId==id)};
    }
    public DashboardResponse Dashboard()=>new() {Revenue=Orders.Sum(x=>x.Price),OrdersCount=Orders.Length,
        BooksBought=Orders.Sum(x=>(long)x.Count),UsersCount=Active.Length,CommentsCount=Reviews.Length,
        AverageBookRating=Reviews.Length==0?0:Reviews.Average(x=>x.Rating)};
    public async Task<LeaderboardResponse> Board(DirectoryClient directory,ListQuery q,int? actor)
    {
        Require(q.Descending);
        var people=await directory.People(Active);
        var users=people.Values.Where(x=>x.ProfileAvailable).Select(p=>(person:p,stats:User(p.UserId))).ToArray();
        LeaderboardRow[] Sort(Func<UserStatisticsResponse,long> key)=>users.Where(x=>key(x.stats)>0)
            .OrderByDescending(x=>key(x.stats)).ThenBy(x=>x.person.Username).ThenBy(x=>x.person.UserId)
            .Select((x,i)=>new LeaderboardRow{UserId=x.person.UserId,Username=x.person.Username,Rank=i+1,
                MoneySpent=x.stats.MoneySpent,BooksBought=x.stats.BooksBought,CommentsLeft=x.stats.CommentsLeft}).ToArray();
        var books=Sort(s=>s.BooksBought);
        var money=Sort(s=>s.MoneySpent);
        var comments=Sort(s=>s.CommentsLeft);
        var sort=string.IsNullOrEmpty(q.SortBy)?"booksBought":q.SortBy;
        var rows=sort switch {"booksBought"=>books,"moneySpent"=>money,"commentsLeft"=>comments,
            _=>throw new Failure(400,"VALIDATION_ERROR","Недопустимая сортировка.")};
        int? Rank(LeaderboardRow[] list)=>list.FirstOrDefault(x=>x.UserId==actor)?.Rank;
        return new(){SortBy=sort,Rows=Slice(rows.Where(x=>x.Username.Contains(q.Search?.Trim()??"",StringComparison.OrdinalIgnoreCase)),q),
            CurrentUserRanks=actor==null?null:new(){BooksBoughtRank=Rank(books),MoneySpentRank=Rank(money),CommentsLeftRank=Rank(comments)}};
    }
}
