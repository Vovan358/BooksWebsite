using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Data.SqlClient;

internal sealed class Account
{
    public int Id {get;set;}
    [MaxLength(64)] public required string Username {get;set;}
    [MaxLength(64)] public required string NormalizedUsername {get;set;}
    public string PasswordHash {get;set;}="";
    [MaxLength(10)] public string Role {get;set;}="User";
    public DateTime CreatedAt {get;set;}=DateTime.UtcNow;
    [ConcurrencyCheck] public DateTime? DeletedAt {get;set;}
    public UpdateProfileRequest Profile {get;set;}=new() {
        AvatarUrl="",Description="",Email="",Country="",City="",Street="",House="",Apartment="",PickupPoint="",
        ShowStats=true,ShowFavorites=true,ShowOrderHistory=false
    };
    public object Summary()=>new {userId=Id,Username,Role,CreatedAt};
    public object Public()=>new {userId=Id,Username,CreatedAt,Profile.AvatarUrl,Profile.Description,
        Profile.ShowFavorites,Profile.ShowStats,Profile.ShowOrderHistory};
    public object Private()=>new {userId=Id,Username,Role,CreatedAt,Profile.AvatarUrl,Profile.Description,Profile.Email,
        Profile.Country,Profile.City,Profile.Street,Profile.House,Profile.Apartment,Profile.PickupPoint,
        Profile.ShowFavorites,Profile.ShowStats,Profile.ShowOrderHistory};
}
internal sealed class IdentityDb(DbContextOptions<IdentityDb> options):BusinessDb(options)
{
    public DbSet<Account> Users=>Set<Account>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Account>().HasIndex(x=>x.NormalizedUsername).IsUnique();
        b.Entity<Account>().Property(x=>x.NormalizedUsername).UseCollation("Latin1_General_100_BIN2");
        b.Entity<Account>().OwnsOne(x=>x.Profile,p=>{
            p.ToTable("UserProfiles");
            p.WithOwner().HasForeignKey("UserId");
        });
    }
}
internal sealed class Accounts(IdentityDb db,RsaSecurityKey key)
{
    private readonly PasswordHasher<Account> hasher=new();
    public IQueryable<Account> Active=>db.Users.Where(x=>x.DeletedAt==null);
    public async Task<Account> Get(int id)
    {
        Require(id>0);
        return await Active.SingleOrDefaultAsync(x=>x.Id==id)??throw new Failure(404,"USER_NOT_FOUND","Профиль не найден.");
    }
    public async Task<object> Register(string username,string password,bool bootstrap=false)
    {
        var name=username.Trim();
        Require(name.Length is >0 and <=64 && password.Length is >=8 and <=128 && !string.IsNullOrWhiteSpace(password));
        var user=new Account {Username=name,NormalizedUsername=name.ToUpperInvariant(),Role=bootstrap?"Admin":"User"};
        user.PasswordHash=hasher.HashPassword(user,password);
        await using var tx=await db.Database.BeginTransactionAsync();
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateException e) when(e.InnerException is SqlException { Number:2601 or 2627 })
        { throw new Failure(409,"USERNAME_TAKEN","Имя уже занято."); }
        var eventId=db.Emit(user.Id,user.Id,user.CreatedAt,new UserRegistered {UserId=user.Id,RegisteredAt=user.CreatedAt});
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new RegistrationResponse {UserId=user.Id, Username=name, StatisticsEventId=eventId};
    }
    public async Task<AuthResponse> Login(LoginRequest input)
    {
        var name=input.Username.Trim().ToUpperInvariant();
        Require(name.Length>0 && input.Password.Length>0);
        var user=await Active.SingleOrDefaultAsync(x=>x.NormalizedUsername==name);
        if(user==null || hasher.VerifyHashedPassword(user,user.PasswordHash,input.Password)==PasswordVerificationResult.Failed)
            throw new Failure(401,"INVALID_CREDENTIALS","Неверное имя или пароль.");
        var expires=DateTime.UtcNow.AddHours(2);
        var token=new JwtSecurityToken("Books.Identity","Books",
            [new Claim("sub",user.Id.ToString()),new Claim("role",user.Role)],
            expires:expires,signingCredentials:new SigningCredentials(key,SecurityAlgorithms.RsaSha256));
        return new AuthResponse {UserId=user.Id,Username=user.Username,Role=user.Role,ExpiresAt=expires,
            Token=new JwtSecurityTokenHandler().WriteToken(token)};
    }
    public async Task<object> Update(int id,UpdateProfileRequest input)
    {
        input.Email=input.Email.Trim();
        Require(input.Email=="" || new EmailAddressAttribute().IsValid(input.Email));
        Require(Encoding.UTF8.GetByteCount(input.AvatarUrl)<=2097152);
        var user=await Get(id);
        db.Entry(user.Profile).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        return user.Private();
    }
    public async Task Delete(int id,int actor)
    {
        Require(id>0);
        var user=await db.Users.SingleOrDefaultAsync(x=>x.Id==id)??throw new Failure(404,"USER_NOT_FOUND","Профиль не найден.");
        Require(user.Role!="Admin",409,"PROTECTED_ACCOUNT","Администратора удалить нельзя.");
        if(user.DeletedAt!=null) return;
        var now=DateTime.UtcNow;
        user.DeletedAt=now;
        db.Emit(id,actor,now,new UserDeleted {UserId=id,DeletedAt=now});
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateConcurrencyException) when(actor!=id)
        {
            if(await Active.AnyAsync(x=>x.Id==id)) throw;
        }
    }
    public async Task<object> List(ListQuery q)
    {
        var users=Active.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(q.Search)) users=users.Where(x=>x.NormalizedUsername.Contains(q.Search.Trim().ToUpperInvariant()));
        var sorted=q.SortBy switch {
            "" or "username"=>q.Descending?users.OrderByDescending(x=>x.Username):users.OrderBy(x=>x.Username),
            "createdAt"=>q.Descending?users.OrderByDescending(x=>x.CreatedAt):users.OrderBy(x=>x.CreatedAt),
            _=>throw new Failure(400,"VALIDATION_ERROR","Недопустимая сортировка.")
        };
        return Slice((await sorted.ThenBy(x=>x.Id).ToListAsync()).Select(x=>x.Summary()),q);
    }
}
