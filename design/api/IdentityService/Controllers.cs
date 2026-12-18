using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Contracts;
using DesignSupport;
[ApiController]
public sealed class AuthController : ControllerBase
{
    /// <summary>Регистрация пользователя</summary>
    /// <remarks>Имя 1–64 символа после trim, пароль 8–128. Имя нормализуется invariant uppercase; роль только User. USERNAME_TAKEN при конфликте. Возвращает EventId регистрации; токен получается отдельным входом.</remarks>
    [HttpPost("/api/v1/auth/register")]
    [ContractAccess("Public")]
    [ProducesResponseType(typeof(RegistrationResponse), 201)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<RegistrationResponse>> Register([FromBody] RegisterRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Вход и получение JWT</summary>
    /// <remarks>Неверное имя или пароль: одинаковый INVALID_CREDENTIALS. Пароль 1–128; не нормализуется. JWT содержит sub, role, iss, aud, exp; время UTC.</remarks>
    [HttpPost("/api/v1/auth/login")]
    [ContractAccess("Public")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class ProfileController : ControllerBase
{
    /// <summary>Свой полный профиль</summary>
    /// <remarks></remarks>
    [HttpGet("/api/v1/profile")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(PrivateProfileResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<PrivateProfileResponse>> GetMine() => throw new NotImplementedException("Design only");

    /// <summary>Сохранить свой профиль</summary>
    /// <remarks>Полная замена полей профиля. Email может быть пустым; непустой должен иметь формат email. Роль, имя и UserId не меняются. Лимиты строк соответствуют IdentityDb; изображения/data URL не более 2 MiB UTF-8.</remarks>
    [HttpPut("/api/v1/profile")]
    [ContractAccess("User")]
    [ProducesResponseType(typeof(PrivateProfileResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<PrivateProfileResponse>> UpdateMine([FromBody] UpdateProfileRequest request) => throw new NotImplementedException("Design only");

    /// <summary>Публичная часть профиля</summary>
    /// <remarks>Не содержит email и адресных полей даже для Admin; собственный полный профиль доступен через /profile.</remarks>
    [HttpGet("/api/v1/users/{userId}/profile")]
    [ContractAccess("Public")]
    [ProducesResponseType(typeof(PublicProfileResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<PublicProfileResponse>> GetPublic([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

    /// <summary>Удалить свой аккаунт</summary>
    /// <remarks>Без тела. ID берётся только из JWT. Обычный User удаляет только себя. Удаление Admin защищено (409 PROTECTED_ACCOUNT). Профиль скрывается, доступ прекращается, клиент удаляет токен. Заказы и отзывы сохраняются. Повтор со старым токеном — 401.</remarks>
    [HttpDelete("/api/v1/profile")]
    [ContractAccess("User")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<IActionResult> DeleteMine() => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class AdminUsersController : ControllerBase
{
    /// <summary>Список пользователей</summary>
    /// <remarks>SortBy: username (по умолчанию), createdAt. Search ищет по имени. PageNumber ≥ 1, PageSize 1–100, по умолчанию 20; второй порядок UserId.</remarks>
    [HttpGet("/api/v1/admin/users")]
    [ContractAccess("Admin")]
    [ProducesResponseType(typeof(Page<UserSummary>), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<Page<UserSummary>>> List([FromQuery] ListQuery query) => throw new NotImplementedException("Design only");

    /// <summary>Удалить учётную запись обычного пользователя</summary>
    /// <remarks>Admin удаляет User. Цель Admin защищена (409 PROTECTED_ACCOUNT). Неизвестный ID — 404. Повтор для удалённого User — 204. Профиль скрывается, вход закрывается, заказы с адресами и отзывы сохраняются без изменений. UserDeleted поступает в Statistics.</remarks>
    [HttpDelete("/api/v1/admin/users/{userId}")]
    [ContractAccess("Admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 404)]
    [ProducesResponseType(typeof(ApiError), 409)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<IActionResult> Delete([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

}
[ApiController]
public sealed class InternalUsersController : ControllerBase
{
    /// <summary>Существование и приватность пользователя</summary>
    /// <remarks>Нет пользователя: 200 с Exists=false и всеми флагами false. Разрешены служебные клиенты Store, Community, Statistics.</remarks>
    [HttpGet("/internal/v1/users/{userId}/access")]
    [ContractAccess("Service")]
    [ProducesResponseType(typeof(ProfileAccessResponse), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<ProfileAccessResponse>> GetAccess([FromRoute] [Range(1, int.MaxValue)] int userId) => throw new NotImplementedException("Design only");

    /// <summary>Имена пользователей по списку ID</summary>
    /// <remarks>ids передаётся повторяемым query-параметром, 1–200 положительных ID. Неизвестные ID пропускаются. Клиенты Store, Community, Statistics.</remarks>
    [HttpGet("/internal/v1/users")]
    [ContractAccess("Service")]
    [ProducesResponseType(typeof(UserSummary[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<UserSummary[]>> GetMany([FromQuery] [Required, MinLength(1), MaxLength(200)] int[] ids) => throw new NotImplementedException("Design only");

    /// <summary>Найти ID по имени</summary>
    /// <remarks>search: 1–64 символа после trim; весь результат для небольшого учебного набора. Клиенты Store, Community, Statistics.</remarks>
    [HttpGet("/internal/v1/users/search")]
    [ContractAccess("Service")]
    [ProducesResponseType(typeof(int[]), 200)]
    [ProducesResponseType(typeof(ApiError), 400)]
    [ProducesResponseType(typeof(ApiError), 401)]
    [ProducesResponseType(typeof(ApiError), 403)]
    [ProducesResponseType(typeof(ApiError), 500)]
    public Task<ActionResult<int[]>> SearchIds([FromQuery] string search) => throw new NotImplementedException("Design only");

}
