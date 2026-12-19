using Microsoft.AspNetCore.Authorization;

[ApiController,Route("api/v1")]
public sealed class SocialController:ControllerBase
{
    private Community Social=>HttpContext.RequestServices.GetRequiredService<Community>();
    private int Actor=>User.Identity?.IsAuthenticated==true?User.Actor():0;
    [HttpGet("books/{bookId}/reviews")]
    public Task<ReviewResponse[]> Reviews(int bookId)=>Social.Reviews(bookId,Actor);
    [HttpGet("/internal/v1/books/social-summary")]
    public Task<BookSocialSummary[]> Summary([FromQuery]int[] ids)=>Social.Summary(ids);
    [Authorize,HttpPost("reviews")]
    public async Task<IActionResult> Add(CreateReviewRequest input)=>StatusCode(201,await Social.Add(input,Actor));
    [Authorize,HttpPost("reviews/{id}/vote")]
    public Task<ReviewResponse> Vote([Range(1,int.MaxValue)]int id,VoteRequest input)=>Social.React(id,Actor,input.Value);
    [Authorize,HttpPost("reviews/{id}/report")]
    public Task<ReviewResponse> Report([Range(1,int.MaxValue)]int id)=>Social.React(id,Actor,null);
    [Authorize,HttpDelete("reviews/{id}")]
    public Task<MutationReceipt> Delete(int id)=>Social.Delete(id,Actor,User.Admin());
    [Authorize,HttpGet("favorites")]
    public Task<List<FavoriteResponse>> Favorites()=>Social.Favorites(Actor);
    [HttpGet("users/{userId}/favorites")]
    public async Task<List<FavoriteResponse>> Public(int userId)
    {
        await HttpContext.RequestServices.GetRequiredService<DirectoryClient>().Check(userId,User,x=>x.ShowFavorites);
        return await Social.Favorites(userId);
    }
    [Authorize,HttpPut("favorites/{bookId}"),HttpDelete("favorites/{bookId}")]
    public async Task<IActionResult> Set(int bookId)
    {
        await Social.Favorite(bookId,Actor,HttpMethods.IsPut(Request.Method));
        return NoContent();
    }
    [Authorize(Roles="Admin"),HttpGet("admin/reviews")]
    public Task<Page<AdminReviewResponse>> List([FromQuery]ListQuery q,[FromQuery]bool onlyReported=false)=>Social.List(q,onlyReported,Actor);
    [Authorize(Roles="Admin"),HttpDelete("admin/reviews/{id}")]
    public Task<MutationReceipt> Moderate(int id)=>Social.Delete(id,Actor,true);
    [Authorize(Roles="Admin"),HttpDelete("admin/books/{bookId}/reviews")]
    public Task<MutationReceipt> Clear(int bookId)=>Social.Clear(bookId,Actor);
}
