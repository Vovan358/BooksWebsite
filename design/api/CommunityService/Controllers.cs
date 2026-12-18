using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Contracts;
using DesignSupport;
[ApiController]
public sealed class ReviewsController : ControllerBase
{
    /// <summary>Отзывы книги</summary>
    /// <remarks>Порядок CreatedAt descending, затем Id; без токена MyVote=0, IsReportedByMe=false. Пустой список означает отсутствие отзывов. Недоступность Store при проверке книги: 503, удалённая книга: 404. ReportsCount — число жалоб, их авторы не раскрываются.</remarks>
    [HttpGet("/api/v1/books/{bookId}/reviews")]
    [ContractAccess("Optional")]
    [ProducesResponseType(typeof(ReviewResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<ReviewResponse[]>> ForBook([FromRoute] [Range(1, int.MaxValue)] int bookId) => throw new NotImplementedException("Design only");

    /// <summary>Оставить отзыв</summary>
    /// <remarks>Rating обязателен 0–10; Text обязателен, может быть пустым, до 1000 символов. Один отзыв пользователя на книгу; повтор: REVIEW_EXISTS. Книга проверяется в Store. Возвращает StatisticsEventId для проверки обработки.</remarks>
    [HttpPost("/api/v1/reviews")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(ReviewMutationResponse), 201)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<ReviewMutationResponse>> Create([FromBody] CreateReviewRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Проголосовать за отзыв</summary>
    /// <remarks>Value только -1 или 1. Повтор текущего голоса снимает голос, противоположный меняет. За собственный отзыв нельзя: OWN_REVIEW_ACTION. Команда переключающая, автоматический сетевой повтор запрещён.</remarks>
    [HttpPost("/api/v1/reviews/{id}/vote")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(ReviewResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<ReviewResponse>> Vote([FromRoute] [Range(1, int.MaxValue)] int id, [FromBody] VoteRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Пожаловаться на отзыв</summary>
    /// <remarks>Без тела. На собственный отзыв нельзя. Повторная жалоба не создаёт дубль, возвращает текущее состояние.</remarks>
    [HttpPost("/api/v1/reviews/{id}/report")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(ReviewResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<ReviewResponse>> Report([FromRoute] [Range(1, int.MaxValue)] int id) => throw new NotImplementedException("Design only");

    /// <summary>Удалить свой отзыв</summary>
    /// <remarks>Владелец или Admin; остальные FORBIDDEN. EventIds содержит ReviewChanged для Statistics. Повторное удаление: 404.</remarks>
    [HttpDelete("/api/v1/reviews/{id}")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(MutationReceipt), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<MutationReceipt>> Delete([FromRoute] [Range(1, int.MaxValue)] int id) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class FavoritesController : ControllerBase
{
    /// <summary>Своё избранное</summary>
    /// <remarks>Сортировка AddedAt descending, затем Book.Id. Данные книг проверяются пакетно через Store, удалённые исключаются. Сбой Store: 503.</remarks>
    [HttpGet("/api/v1/favorites")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(FavoriteResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<FavoriteResponse[]>> Mine() => throw new NotImplementedException("Design only");

    /// <summary>Разрешённое избранное пользователя</summary>
    /// <remarks>Владелец/Admin обходят ShowFavorites; остальные, включая гостя, только при открытом флаге. Закрыто: PRIVATE_SECTION. Сбой проверки прав или книги: DEPENDENCY_UNAVAILABLE. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.</remarks>
    [HttpGet("/api/v1/users/{userId}/favorites")]
    [ContractAccess("Optional")]
    [ProducesResponseType(typeof(FavoriteResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<FavoriteResponse[]>> ForUser([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

    /// <summary>Добавить книгу в избранное</summary>
    /// <remarks>Без тела. Повторное добавление: 204, дубликата нет. Книга должна существовать и не быть удалённой.</remarks>
    [HttpPut("/api/v1/favorites/{bookId}")]
    [ContractAccess("User")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<IActionResult> Add([FromRoute] [Range(1, int.MaxValue)] int bookId) => throw new NotImplementedException("Design only");

    /// <summary>Убрать книгу из избранного</summary>
    /// <remarks>Повторное удаление также 204.</remarks>
    [HttpDelete("/api/v1/favorites/{bookId}")]
    [ContractAccess("User")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<IActionResult> Remove([FromRoute] [Range(1, int.MaxValue)] int bookId) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class AdminReviewsController : ControllerBase
{
    /// <summary>Отзывы для модерации</summary>
    /// <remarks>onlyReported default false. SortBy: createdAt (default descending), rating, reportsCount. Search по тексту/автору; названия книг пакетно из Store; сбой зависимости 503.</remarks>
    [HttpGet("/api/v1/admin/reviews")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(Page<AdminReviewResponse>), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<Page<AdminReviewResponse>>> List([FromQuery] ListQuery query, [FromQuery] bool onlyReported = false) => throw new NotImplementedException("Design only");

    /// <summary>Удалить отзыв администратором</summary>
    /// <remarks>Возвращает EventIds событий ReviewChanged.</remarks>
    [HttpDelete("/api/v1/admin/reviews/{id}")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(MutationReceipt), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<MutationReceipt>> Delete([FromRoute] [Range(1, int.MaxValue)] int id) => throw new NotImplementedException("Design only");

    /// <summary>Очистить отзывы книги</summary>
    /// <remarks>По событию ReviewChanged на удалённый отзыв. EventIds может быть пустым при отсутствии отзывов. Книга проверяется в Store; сбой 503.</remarks>
    [HttpDelete("/api/v1/admin/books/{bookId}/reviews")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(MutationReceipt), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<MutationReceipt>> ClearBook([FromRoute] [Range(1, int.MaxValue)] int bookId) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class InternalSocialController : ControllerBase
{
    /// <summary>Социальная сводка книг</summary>
    /// <remarks>Клиент Store. ids: 1–200 положительных значений. Один результат на каждый уникальный ID; при отсутствии данных счётчики 0, средняя null. Читает только CommunityDb; существование книги здесь не проверяется.</remarks>
    [HttpGet("/internal/v1/books/social-summary")]
    [ContractAccess("Service")]
    [ProducesResponseType(typeof(BookSocialSummary[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<BookSocialSummary[]>> Get([FromQuery] [Required, MinLength(1), MaxLength(200)] int[] ids) => throw new NotImplementedException("Design only");

}
