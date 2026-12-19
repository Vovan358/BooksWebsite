using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

[ApiController,Route("api/v1")]
public sealed class StoreController:ControllerBase
{
    private Catalog Catalog=>HttpContext.RequestServices.GetRequiredService<Catalog>();
    private Orders Orders=>HttpContext.RequestServices.GetRequiredService<Orders>();

    [HttpGet("books")]
    public Task<List<BookResponse>> All()=>Catalog.All();
    [HttpGet("books/{id}")]
    public Task<BookResponse> Get(int id)=>Catalog.One(id);
    [HttpGet("/internal/v1/books")]
    public Task<object> Lookup([FromQuery]int[] ids)=>Catalog.Lookup(ids);

    [Authorize,HttpPost("orders")]
    public async Task<IActionResult> Create(CreateOrderRequest input)
    {
        var result=await Orders.Create(User.Actor(),input);
        return StatusCode(result.Status,result.Response);
    }
    [Authorize,HttpGet("orders/mine")]
    public Task<OrderResponse[]> Mine()=>Orders.History(User.Actor(),User.Actor(),User.Admin(),true);
    [HttpGet("users/{userId}/orders")]
    public Task<OrderResponse[]> ForUser(int userId)=>
        Orders.History(userId,User.Identity?.IsAuthenticated==true?User.Actor():null,User.Admin());

    [Authorize(Roles="Admin"),HttpGet("admin/orders")]
    public Task<Page<OrderResponse>> ListOrders([FromQuery]ListQuery q)=>Orders.List(q);
    [Authorize(Roles="Admin"),HttpGet("admin/books")]
    public Task<Page<BookResponse>> Books([FromQuery]ListQuery q)=>Catalog.List(q);
    [Authorize(Roles="Admin"),HttpPost("admin/books")]
    public async Task<IActionResult> CreateBook(BookUpsertRequest input)=>StatusCode(201,await Catalog.Save(null,input));
    [Authorize(Roles="Admin"),HttpPut("admin/books/{id}")]
    public Task<BookResponse> Update(int id,BookUpsertRequest input)=>Catalog.Save(id,input);
    [Authorize(Roles="Admin"),HttpPatch("admin/books/{id}/visibility")]
    public async Task<IActionResult> SetHidden(int id,[FromQuery,BindRequired]bool hidden,[FromQuery,Required]byte[] version)
    {
        await Catalog.Hide(id,hidden,version);
        return NoContent();
    }
    [Authorize(Roles="Admin"),HttpDelete("admin/books/{id}")]
    public Task<MutationReceipt> Delete(int id,[FromQuery,Required]byte[] version)=>Catalog.Delete(id,version,User.Actor());
}
