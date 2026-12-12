namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(
    string Name,
    DateTimeOffset EndTime,
    string? Description = null,
    decimal StartPrice = 0,
    DateTimeOffset? StartTime = null,
    int? CategoryId = null);