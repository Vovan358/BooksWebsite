using Microsoft.AspNetCore.Authorization;

[ApiController,Route("api/v1")]
public sealed class UsersController : ControllerBase
{
    private Accounts Accounts=>HttpContext.RequestServices.GetRequiredService<Accounts>();
    [HttpPost("auth/register")]
    public async Task<IActionResult> Register(RegisterRequest input)=>StatusCode(201,await Accounts.Register(input.Username,input.Password));
    [HttpPost("auth/login")]
    public Task<AuthResponse> Login(LoginRequest input)=>Accounts.Login(input);
    [Authorize,HttpGet("profile")]
    public async Task<object> Mine()=>(await Accounts.Get(User.Actor())).Private();
    [Authorize,HttpPut("profile")]
    public Task<object> Update(UpdateProfileRequest input)=>Accounts.Update(User.Actor(),input);
    [HttpGet("users/{userId}/profile")]
    public async Task<object> Public(int userId)=>(await Accounts.Get(userId)).Public();
    [Authorize(Roles="Admin"),HttpGet("admin/users")]
    public Task<object> List([FromQuery] ListQuery q)=>Accounts.List(q);
    [Authorize,HttpDelete("profile")]
    public async Task<IActionResult> DeleteSelf()
    {
        await Accounts.Delete(User.Actor(),User.Actor());
        return NoContent();
    }
    [Authorize(Roles="Admin"),HttpDelete("admin/users/{userId}")]
    public async Task<IActionResult> Delete(int userId)
    {
        await Accounts.Delete(userId,User.Actor());
        return NoContent();
    }

    [HttpGet("/internal/v1/users/{userId}/access")]
    public async Task<ProfileAccessResponse> Access(int userId)
    {
        Require(userId>0);
        var user=await Accounts.Active.SingleOrDefaultAsync(x=>x.Id==userId);
        return user==null?new():new() {Exists=true,ShowFavorites=user.Profile.ShowFavorites,
            ShowOrderHistory=user.Profile.ShowOrderHistory,ShowStats=user.Profile.ShowStats};
    }
    [HttpGet("/internal/v1/users")]
    public async Task<object> Lookup([FromQuery]int[] ids)
    {
        Require(ids.Length is >0 and <=200 && ids.All(x=>x>0));
        var db=HttpContext.RequestServices.GetRequiredService<IdentityDb>();
        return (await db.Users.Where(x=>ids.Contains(x.Id)).ToListAsync())
            .Select(x=>new {userId=x.Id,x.Username,x.Role,x.CreatedAt,profileAvailable=x.DeletedAt==null});
    }
    [HttpGet("/internal/v1/users/search")]
    public async Task<int[]> Search([FromQuery]string search)
    {
        var name=search.Trim().ToUpperInvariant();
        Require(name.Length is >0 and <=64);
        return await Accounts.Active.Where(x=>x.NormalizedUsername.Contains(name)).Select(x=>x.Id).ToArrayAsync();
    }
}
