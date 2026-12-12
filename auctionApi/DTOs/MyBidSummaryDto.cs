using SimpleAuctions.Models;
namespace SimpleAuctions.DTOs;

public record MyBidSummaryDto(
    int AuctionId,
    string AuctionName,
    AuctionStatus Status,
    decimal MyHighestBid,
    decimal? CurrentPrice,
    int MyBidCount,
    bool IsLeading,
    bool IsWinner);
