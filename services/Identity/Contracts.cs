using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
namespace Contracts;
public sealed class Caller
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool IsAdmin { get; set; } = default!;
}
public sealed class Page<T>
{
    [Required(AllowEmptyStrings = true)]
    public IReadOnlyList<T> Items { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int PageNumber { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int PageSize { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int TotalItems { get; set; } = default!;
}
public sealed class ListQuery
{
    [MaxLength(200)]
    public string? Search { get; set; }
    [MaxLength(32)]
    public string SortBy { get; set; } = "";
    public bool Descending { get; set; } = true;
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
public sealed class ApiError
{
    [Required(AllowEmptyStrings = true)]
    public string Code { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string Message { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string TraceId { get; set; } = default!;
    public Dictionary<string, string[]>? Errors { get; set; } = default!;
}
public sealed class RegisterRequest
{
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(128)]
    public string Password { get; set; } = default!;
}
public sealed class LoginRequest
{
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(128)]
    public string Password { get; set; } = default!;
}
public sealed class AuthResponse
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string Role { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string Token { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime ExpiresAt { get; set; } = default!;
}
public sealed class RegistrationResponse
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public Guid StatisticsEventId { get; set; } = default!;
}
public sealed class UpdateProfileRequest
{
    [Required(AllowEmptyStrings = true)]
    [MaxLength(2097152)]
    public string AvatarUrl { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(60)]
    public string Description { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(254)]
    public string Email { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string Country { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string City { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(200)]
    public string Street { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(32)]
    public string House { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(32)]
    public string Apartment { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public string PickupPoint { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowFavorites { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowOrderHistory { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowStats { get; set; } = default!;
}
public sealed class PrivateProfileResponse
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string Role { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime CreatedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(2097152)]
    public string AvatarUrl { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(60)]
    public string Description { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(254)]
    public string Email { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string Country { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string City { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(200)]
    public string Street { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(32)]
    public string House { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(32)]
    public string Apartment { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public string PickupPoint { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowFavorites { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowOrderHistory { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowStats { get; set; } = default!;
}
public sealed class PublicProfileResponse
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(2097152)]
    public string AvatarUrl { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(60)]
    public string Description { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime CreatedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowFavorites { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowOrderHistory { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowStats { get; set; } = default!;
}
public sealed class ProfileAccessResponse
{
    [Required(AllowEmptyStrings = true)]
    public bool Exists { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowFavorites { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowOrderHistory { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [JsonRequired] public bool ShowStats { get; set; } = default!;
}
public sealed class UserSummary
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string Role { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime CreatedAt { get; set; } = default!;
}
public sealed class EventEnvelope<T>
{
    [Required(AllowEmptyStrings = true)]
    public Guid EventId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string EventType { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int SchemaVersion { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int EntityId { get; set; } = default!;
    public int? ActorUserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime OccurredAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public T Payload { get; set; } = default!;
    public string? TraceParent { get; set; } = default!;
    public string? TraceState { get; set; } = default!;
}
public sealed class UserRegistered
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime RegisteredAt { get; set; } = default!;
}
public sealed class UserDeleted
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime DeletedAt { get; set; } = default!;
}

