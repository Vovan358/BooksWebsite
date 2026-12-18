using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Contracts;
using DesignSupport;
[ApiController]
public sealed class LeaderboardController : ControllerBase
{
    /// <summary>Рейтинг покупателей</summary>
    /// <remarks>SortBy: booksBought (default), moneySpent, commentsLeft; только descending=true. Показатели &gt; 0, затем текущее Username по возрастанию, затем UserId. Rank — последовательный номер в полном рейтинге до поиска/пагинации. Search по имени. Без JWT CurrentUserRanks=null; нулевой показатель даёт null для места. PageSize 1–100.</remarks>
    [HttpGet("/api/v1/leaderboard")]
    [ContractAccess("Optional")]
    [ProducesResponseType(typeof(LeaderboardResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<LeaderboardResponse>> Get([FromQuery] ListQuery query) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class UserStatisticsController : ControllerBase
{
    /// <summary>Свои показатели</summary>
    /// <remarks>При отсутствии фактов показатели 0.</remarks>
    [HttpGet("/api/v1/statistics/mine")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(UserStatisticsResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<UserStatisticsResponse>> Mine() => throw new NotImplementedException("Design only");

    /// <summary>Разрешённая статистика пользователя</summary>
    /// <remarks>Владелец/Admin обходят ShowStats; остальные, включая гостя, только при открытом флаге. Нет пользователя: 404; закрыто:403; сбой Identity:503. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.</remarks>
    [HttpGet("/api/v1/users/{userId}/statistics")]
    [ContractAccess("Optional")]
    [ProducesResponseType(typeof(UserStatisticsResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<UserStatisticsResponse>> ForUser([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class AdminStatisticsController : ControllerBase
{
    /// <summary>Сводка магазина</summary>
    /// <remarks>Число пользователей, заказов, книг, отзывов, выручка и средняя всех активных оценок. Нет отзывов: средняя 0. Только локальные факты, показатели могут отставать до обработки события.</remarks>
    [HttpGet("/api/v1/admin/statistics")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(DashboardResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<DashboardResponse>> Dashboard() => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class EventStatusController : ControllerBase
{
    /// <summary>Проверить обработку своего события</summary>
    /// <remarks>Непустой UUID. Для обработанного события инициатора/Admin Processed=true. Для неизвестного, ещё не обработанного и недоступного чужого события одинаковый 200 Processed=false. Принимаются EventId UserRegistered, OrderCreated, ReviewChanged, не BookDeleted. Опрос до 30 секунд с интервалом 500 мс, затем сообщение об отставании и периодическое чтение 5 секунд только видимой вкладки; это не задержка операции.</remarks>
    [HttpGet("/api/v1/statistics/events/{eventId}")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(EventStatusResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    [ProducesResponseType(typeof(ApiError), 503)]
    public Task<ActionResult<EventStatusResponse>> Get([FromRoute] Guid eventId) => throw new NotImplementedException("Design only");

}
