using Microsoft.AspNetCore.Authorization;

[ApiController,Route("api/v1")]
public sealed class StatisticsController:ControllerBase
{
    private Facts Facts=>HttpContext.RequestServices.GetRequiredService<Facts>();
    private DirectoryClient Directory=>HttpContext.RequestServices.GetRequiredService<DirectoryClient>();
    [HttpGet("leaderboard")]
    public async Task<LeaderboardResponse> Board([FromQuery]ListQuery q)
    {
        Require(q.Descending && q.SortBy is "" or "booksBought" or "moneySpent" or "commentsLeft");
        return await new Totals(await Facts.Read()).Board(Directory,q,User.Identity?.IsAuthenticated==true?User.Actor():null);
    }
    [Authorize,HttpGet("statistics/mine")]
    public async Task<UserStatisticsResponse> Mine()=>new Totals(await Facts.Read()).User(User.Actor());
    [HttpGet("users/{userId}/statistics")]
    public async Task<UserStatisticsResponse> ForUser(int userId)
    {
        await Directory.Check(userId,User,x=>x.ShowStats);
        return new Totals(await Facts.Read()).User(userId);
    }
    [Authorize(Roles="Admin"),HttpGet("admin/statistics")]
    public async Task<DashboardResponse> Dashboard()=>new Totals(await Facts.Read()).Dashboard();
    [Authorize,HttpGet("statistics/events/{eventId}")]
    public async Task<EventStatusResponse> Status(Guid eventId)
    {
        Require(eventId!=Guid.Empty);
        var processed=(await Facts.Read()).Any(x=>x.EventId==eventId && (User.Admin()||x.Actor==User.Actor()));
        return new(){EventId=eventId,Processed=processed};
    }
}
