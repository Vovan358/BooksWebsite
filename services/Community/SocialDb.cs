using System.ComponentModel.DataAnnotations.Schema;

internal class BookState
{
    [Key,DatabaseGenerated(DatabaseGeneratedOption.None)] public int BookId {get;set;}
    public bool Deleted {get;set;}
}
[Index(nameof(BookId),nameof(UserId),IsUnique=true)]
internal class Review
{
    public int Id {get;set;}
    public int UserId {get;set;}
    public int BookId {get;set;}
    [MaxLength(64)] public required string Author {get;set;}
    [MaxLength(1000)] public required string Text {get;set;}
    public DateTime CreatedAt {get;set;}=DateTime.UtcNow;
    public byte Rating {get;set;}
    public List<Vote> Votes {get;set;}=[];
    public List<Report> Reports {get;set;}=[];
    public ReviewResponse View(int actor,bool active)=>new() {
        Id=Id,BookId=BookId,UserId=UserId,Author=Author,Text=Text,CreatedAt=CreatedAt,Rating=Rating,ProfileAvailable=active,
        Score=Votes.Sum(v=>v.Value),MyVote=Votes.FirstOrDefault(v=>v.UserId==actor)?.Value??0,
        IsReportedByMe=Reports.Any(v=>v.UserId==actor),ReportsCount=Reports.Count
    };
}
[PrimaryKey(nameof(ReviewId),nameof(UserId))]
internal class Vote
{
    public int ReviewId {get;set;}
    public int UserId {get;set;}
    public short Value {get;set;}
}
[PrimaryKey(nameof(ReviewId),nameof(UserId))]
internal class Report
{
    public int ReviewId {get;set;}
    public int UserId {get;set;}
}
[PrimaryKey(nameof(BookId),nameof(UserId))]
internal class Favorite
{
    public int BookId {get;set;}
    public int UserId {get;set;}
    public DateTime AddedAt {get;set;}=DateTime.UtcNow;
}
internal class Processed
{
    [Key] public Guid EventId {get;set;}
}

internal sealed class SocialDb(DbContextOptions<SocialDb> options):BusinessDb(options)
{
    public DbSet<BookState> BookStates=>Set<BookState>();
    public DbSet<Review> Comments=>Set<Review>();
    public DbSet<Favorite> FavoriteBooks=>Set<Favorite>();
    public DbSet<Processed> ProcessedMessages=>Set<Processed>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Vote>().ToTable("CommentVotes");
        b.Entity<Report>().ToTable("CommentReports");
        b.Entity<Review>().HasOne<BookState>().WithMany().HasForeignKey(x=>x.BookId);
        b.Entity<Favorite>().HasOne<BookState>().WithMany().HasForeignKey(x=>x.BookId);
    }
    public async Task<BookState> Lock(int id)
    {
        var state=await BookStates.FromSqlInterpolated(
            $"SELECT * FROM BookStates WITH (UPDLOCK,HOLDLOCK) WHERE BookId={id}").SingleOrDefaultAsync();
        if(state==null) state=BookStates.Add(new BookState{BookId=id}).Entity;
        return state;
    }
    public Guid Change(Review r,int? actor,bool deleted)
    {
        var now=DateTime.UtcNow;
        return Emit(r.Id,actor,now,new ReviewChanged {CommentId=r.Id,BookId=r.BookId,UserId=r.UserId,Rating=r.Rating,
            Version=deleted?2:1,IsDeleted=deleted,OccurredAt=now});
    }
    public async Task<MutationReceipt> Clear(int bookId,int? actor)
    {
        var reviews=await Comments.Where(r=>r.BookId==bookId).ToListAsync();
        Comments.RemoveRange(reviews);
        return new() {EventIds=reviews.Select(r=>Change(r,actor,true)).ToArray()};
    }
}

internal sealed class Deletions(SocialDb db):IHandler
{
    public async Task Handle(EventEnvelope<JsonElement> msg,CancellationToken ct)
    {
        var id=msg.EntityId;
        if(msg.Payload.GetProperty("bookId").GetInt32()!=id) throw new InvalidDataException();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var state=await db.Lock(id);
        if(await db.ProcessedMessages.AnyAsync(x=>x.EventId==msg.EventId,ct)) return;
        state.Deleted=true;
        await db.Clear(id,msg.ActorUserId);
        await db.FavoriteBooks.Where(x=>x.BookId==id).ExecuteDeleteAsync(ct);
        db.ProcessedMessages.Add(new(){EventId=msg.EventId});
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
