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
public sealed class ProfileAccessResponse
{
    [Required(AllowEmptyStrings = true)]
    public bool Exists { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool ShowFavorites { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool ShowOrderHistory { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool ShowStats { get; set; } = default!;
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
public sealed class UserStatisticsResponse
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long OrdersCount { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long BooksBought { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long MoneySpent { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long CommentsLeft { get; set; } = default!;
}
public sealed class LeaderboardRow
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(64)]
    public string Username { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int Rank { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long BooksBought { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long MoneySpent { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long CommentsLeft { get; set; } = default!;
}
public sealed class UserRanks
{
    public int? BooksBoughtRank { get; set; } = default!;
    public int? MoneySpentRank { get; set; } = default!;
    public int? CommentsLeftRank { get; set; } = default!;
}
public sealed class LeaderboardResponse
{
    [Required(AllowEmptyStrings = true)]
    public Page<LeaderboardRow> Rows { get; set; } = default!;
    public UserRanks? CurrentUserRanks { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(32)]
    public string SortBy { get; set; } = default!;
}
public sealed class DashboardResponse
{
    [Required(AllowEmptyStrings = true)]
    public long Revenue { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long OrdersCount { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long UsersCount { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long CommentsCount { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long BooksBought { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public double AverageBookRating { get; set; } = default!;
}
public sealed class EventStatusResponse
{
    [Required(AllowEmptyStrings = true)]
    public Guid EventId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool Processed { get; set; } = default!;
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
public sealed class OrderCreated
{
    [Required(AllowEmptyStrings = true)]
    public int OrderId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime OrderedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long TotalPrice { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int BooksCount { get; set; } = default!;
}
public sealed class ReviewChanged
{
    [Required(AllowEmptyStrings = true)]
    public int CommentId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int BookId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [Range(0, 10)]
    public byte Rating { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long Version { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool IsDeleted { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime OccurredAt { get; set; } = default!;
}
public sealed class UserDeleted
{
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime DeletedAt { get; set; } = default!;
}
