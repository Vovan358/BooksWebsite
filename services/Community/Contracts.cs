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
public sealed class CreateReviewRequest
{
    [Required(AllowEmptyStrings = true)]
    public int BookId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(1000)]
    public string Text { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [Range(0, 10)]
    [JsonRequired] public byte Rating { get; set; } = default!;
}
public sealed class VoteRequest
{
    [Required(AllowEmptyStrings = true)]
    [Range(-1, 1)]
    public short Value { get; set; } = default!;
}
public sealed class ReviewResponse
{
    public bool ProfileAvailable { get; set; }
    [Required(AllowEmptyStrings = true)]
    public int Id { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int BookId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int UserId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(200)]
    public string Author { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(1000)]
    public string Text { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [Range(0, 10)]
    public byte Rating { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime CreatedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int Score { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public short MyVote { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool IsReportedByMe { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int ReportsCount { get; set; } = default!;
}
public sealed class ReviewMutationResponse
{
    [Required(AllowEmptyStrings = true)]
    public ReviewResponse Review { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public Guid StatisticsEventId { get; set; } = default!;
}
public sealed class MutationReceipt
{
    [Required(AllowEmptyStrings = true)]
    public Guid[] EventIds { get; set; } = default!;
}
public sealed class BookSocialSummary
{
    [Required(AllowEmptyStrings = true)]
    public int BookId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int CommentsCount { get; set; } = default!;
    public double? AverageRating { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int FavoritesCount { get; set; } = default!;
}
public sealed class BookLookupResponse
{
    [Required(AllowEmptyStrings = true)]
    public int Id { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public string Title { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(200)]
    public string Author { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public long Price { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public int Stock { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(1000)]
    public string Description { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    [MaxLength(2097152)]
    public string ImageUrl { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime CreatedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool IsHidden { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public bool IsDeleted { get; set; } = default!;
}
public sealed class FavoriteResponse
{
    [Required(AllowEmptyStrings = true)]
    public BookLookupResponse Book { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime AddedAt { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public BookSocialSummary Social { get; set; } = default!;
}
public sealed class AdminReviewResponse
{
    [Required(AllowEmptyStrings = true)]
    public ReviewResponse Review { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public string BookTitle { get; set; } = default!;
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
public sealed class BookDeleted
{
    [Required(AllowEmptyStrings = true)]
    public int BookId { get; set; } = default!;
    [Required(AllowEmptyStrings = true)]
    public DateTime DeletedAt { get; set; } = default!;
}
