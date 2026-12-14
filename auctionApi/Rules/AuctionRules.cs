using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    // Högsta budet som lades före sluttiden, sena bud räknas inte (AV-08)
    public static Bid? GetHighestValidBid(IEnumerable<Bid> bids, DateTimeOffset endTime) =>
        bids.Where(b => b.Time < endTime)
            .OrderByDescending(b => b.Amount)
            .FirstOrDefault();

    // Räknar ut vinnaren av en auktion (AV-08)
    public static int? GetWinnerId(IEnumerable<Bid> bids, DateTimeOffset endTime, DateTimeOffset now)
    {
        // Ingen vinnare så länge auktionen pågår
        if (now < endTime)
            return null;
        return GetHighestValidBid(bids, endTime)?.BuyerId;
    }

    // Som ovan, men en avbruten auktion har aldrig någon vinnare
    public static int? GetWinnerId(Auction auction, IEnumerable<Bid> bids, DateTimeOffset now) =>
        auction.CancelledAt is not null ? null : GetWinnerId(bids, auction.EndTime, now);

    // Status räknas ut från tiderna, en avbruten auktion räknas som avslutad
    public static AuctionStatus GetStatus(DateTimeOffset startTime, DateTimeOffset endTime,
        DateTimeOffset? cancelledAt, DateTimeOffset now)
    {
        if (cancelledAt is not null || now >= endTime)
            return AuctionStatus.Ended;
        if (now < startTime)
            return AuctionStatus.NotStarted;
        return AuctionStatus.Ongoing;
    }

    public static AuctionStatus GetStatus(Auction auction, DateTimeOffset now) =>
        GetStatus(auction.StartTime, auction.EndTime, auction.CancelledAt, now);

    // Kontroll av en ny auktion, starttid saknas betyder att den startar direkt
    public static string? ValidateNew(CreateAuctionDto data, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200)
            return "Name (1–200 characters) is required.";
        if (data.Description is { Length: > 2000 })
            return "Description can be at most 2000 characters.";
        if (data.StartPrice < 0 || decimal.Round(data.StartPrice, 2) != data.StartPrice)
            return "Start price must be 0 or more with at most two decimals.";
        if (data.EndTime <= now || data.EndTime.Year < 1000)
            return "EndTime must be in the future.";
        var start = data.StartTime ?? now;
        if (start >= data.EndTime)
            return "StartTime must be before endTime.";
        return null;
    }

    // En admin kan bara avbryta en auktion som inte redan är avbruten eller avslutad
    public static string? ValidateCancel(Auction auction, DateTimeOffset now)
    {
        if (auction.CancelledAt is not null)
            return "Auction is already cancelled.";
        if (now >= auction.EndTime)
            return "Auction has already ended.";
        return null;
    }

    public static AuctionSummaryDto ToSummary(Auction a, decimal? currentPrice, DateTimeOffset now) =>
        new(a.Id, a.Name, a.Description, a.StartPrice, a.StartTime, a.EndTime, a.SellerId,
            a.CategoryId, currentPrice, GetStatus(a, now), a.CancelledAt is not null);
}
