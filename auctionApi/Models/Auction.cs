namespace SimpleAuctions.Models;

public record Auction(
    int Id,
    string Name,
    string? Description,
    decimal StartPrice,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int SellerId,
    int? CategoryId,
    DateTimeOffset? CancelledAt = null,
    int? CancelledBy = null);