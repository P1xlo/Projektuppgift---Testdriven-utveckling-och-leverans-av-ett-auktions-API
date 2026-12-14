using SimpleAuctions.Models;
namespace SimpleAuctions.DTOs;

public record AuctionSummaryDto(
    int Id,
    string Name,
    string? Description,
    decimal StartPrice,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int SellerId,
    int? CategoryId,
    decimal? CurrentPrice,
    AuctionStatus Status,
    bool Cancelled);
