using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Contracts;
using DesignSupport;
[ApiController]
public sealed class BooksController : ControllerBase
{
    /// <summary>Полный доступный каталог</summary>
    /// <remarks>Без скрытых/удалённых книг; поиск, фильтры, сортировка и пагинация выполняются в браузере. Нет отзывов: SocialAvailable=true, AverageRating=null, CommentsCount=0. Сбой Community: SocialAvailable=false, Social=null, ответ 200.</remarks>
    [HttpGet("/api/v1/books")]
    [ContractAccess("Public")]
    [ProducesResponseType(typeof(BookResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<BookResponse[]>> GetAll() => throw new NotImplementedException("Design only");

    /// <summary>Карточка доступной книги</summary>
    /// <remarks>Скрытая/удалённая/неизвестная книга: BOOK_NOT_FOUND. Сбой Community даёт 200 с SocialAvailable=false; SoldCount читается из StoreDb.</remarks>
    [HttpGet("/api/v1/books/{id}")]
    [ContractAccess("Public")]
    [ProducesResponseType(typeof(BookResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<BookResponse>> Get([FromRoute] [Range(1, int.MaxValue)] int id) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class OrdersController : ControllerBase
{
    /// <summary>Оформить заказ</summary>
    /// <remarks>1–100 позиций; BookId &gt; 0, Quantity 1–100000. Повторные BookId объединяются с проверкой переполнения. Адрес 1–1000 символов после trim. Непустой UUID IdempotencyKey. Цены определяет сервер. Повтор того же ключа/содержимого: 200 с прежним заказом; другая нагрузка: IDEMPOTENCY_CONFLICT. Нет доступной книги/остатка: BOOK_UNAVAILABLE/INSUFFICIENT_STOCK; конкуренция: CONCURRENCY_CONFLICT (409). Брокер/Redis не отменяют сохранённый заказ.</remarks>
    [HttpPost("/api/v1/orders")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(OrderResponse), 201)]
    [ProducesResponseType(typeof(OrderResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Свои заказы</summary>
    /// <remarks>С адресами; Date по убыванию, затем Id. Без серверной пагинации для учебного объёма.</remarks>
    [HttpGet("/api/v1/orders/mine")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(OrderResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<OrderResponse[]>> Mine() => throw new NotImplementedException("Design only");

    /// <summary>Разрешённая история пользователя</summary>
    /// <remarks>Владелец/Admin обходят флаг ShowOrderHistory и видят DeliveryAddress. Прочие получают историю только при открытом флаге, поле DeliveryAddress отсутствует в JSON. Закрыто: PRIVATE_SECTION; нет пользователя: USER_NOT_FOUND; сбой проверки: DEPENDENCY_UNAVAILABLE. Без токена допускается открытая история. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.</remarks>
    [HttpGet("/api/v1/users/{userId}/orders")]
    [ContractAccess("Optional")]
    [ProducesResponseType(typeof(OrderResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<OrderResponse[]>> ForUser([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class AdminStoreController : ControllerBase
{
    /// <summary>Каталог администратора</summary>
    /// <remarks>Включает скрытые, исключает логически удалённые. SortBy: title (default), price, stock, createdAt; Search по названию/автору. При сбое Community социальная часть недоступна, основные данные возвращаются.</remarks>
    [HttpGet("/api/v1/admin/books")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(Page<BookResponse>), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<Page<BookResponse>>> Books([FromQuery] ListQuery query) => throw new NotImplementedException("Design only");

    /// <summary>Добавить книгу</summary>
    /// <remarks>Title 1–300, Author 1–200; Price ≥ 0, Stock ≥ 0; Description до 1000; изображение до 2 MiB UTF-8. RowVersion должен отсутствовать/null. CSV-импорт остаётся последовательными запросами клиента.</remarks>
    [HttpPost("/api/v1/admin/books")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(BookResponse), 201)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<BookResponse>> Create([FromBody] BookUpsertRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Изменить книгу</summary>
    /// <remarks>Полная замена полей BookUpsertRequest; RowVersion обязателен, 8 байтов в Base64. Устаревшая версия: CONCURRENCY_CONFLICT. Удалённая книга: BOOK_NOT_FOUND.</remarks>
    [HttpPut("/api/v1/admin/books/{id}")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(BookResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<BookResponse>> Update([FromRoute] [Range(1, int.MaxValue)] int id, [FromBody] BookUpsertRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Скрыть или вернуть книгу в продажу</summary>
    /// <remarks>hidden — обязательный query bool, version — обязательный query Base64 из 8 байтов (URL-encoded). Удалённую книгу восстановить нельзя.</remarks>
    [HttpPatch("/api/v1/admin/books/{id}/visibility")]
    [ContractAccess("Admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<IActionResult> SetHidden([FromRoute] [Range(1, int.MaxValue)] int id, [FromQuery] [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] bool hidden, [FromQuery] [Required, MinLength(8), MaxLength(8)] byte[] version) => throw new NotImplementedException("Design only");

    /// <summary>Удалить допустимую книгу</summary>
    /// <remarks>version — обязательный query Base64 из 8 байтов. При наличии позиций заказов: BOOK_HAS_ORDERS (409), используйте скрытие. Возвращённый EventId относится к BookDeleted для Community, а не к статусу Statistics. Клиент перечитывает каталог; статистика после цепочки очистки обновляется обычным периодическим чтением.</remarks>
    [HttpDelete("/api/v1/admin/books/{id}")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(MutationReceipt), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<MutationReceipt>> Delete([FromRoute] [Range(1, int.MaxValue)] int id, [FromQuery] [Required, MinLength(8), MaxLength(8)] byte[] version) => throw new NotImplementedException("Design only");

    /// <summary>Заказы всех пользователей</summary>
    /// <remarks>С адресами. SortBy: date (default descending), totalPrice; Search по имени через Identity. При сбое зависимого поиска: 503. PageSize 1–100.</remarks>
    [HttpGet("/api/v1/admin/orders")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(Page<OrderResponse>), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<Page<OrderResponse>>> Orders([FromQuery] ListQuery query) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class InternalBooksController : ControllerBase
{
    /// <summary>Основные данные книг</summary>
    /// <remarks>Клиент Community. ids: 1–200 положительных значений. Возвращает существующие, включая скрытые и отметки удаления; неизвестные пропускаются. Читает только StoreDb, Community не вызывает.</remarks>
    [HttpGet("/internal/v1/books")]
    [ContractAccess("Service")]
    [ProducesResponseType(typeof(BookBaseResponse[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<BookBaseResponse[]>> Lookup([FromQuery] [Required, MinLength(1), MaxLength(200)] int[] ids) => throw new NotImplementedException("Design only");

}
