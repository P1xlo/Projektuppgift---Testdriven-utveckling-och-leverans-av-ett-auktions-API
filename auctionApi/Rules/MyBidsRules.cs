using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

// Version B av mina bud: en sammanfattning per auktion
public static class MyBidsRules
{
    public static MyBidSummaryDto Summarize(int userId, Auction auction, IEnumerable<Bid> allBids,
        DateTimeOffset now)
    {
        var bids = allBids.ToList();
        var mine = bids.Where(b => b.BuyerId == userId).ToList();
        var highest = AuctionRules.GetHighestValidBid(bids, auction.EndTime);
        var status = AuctionRules.GetStatus(auction, now);
        int? winnerId = AuctionRules.GetWinnerId(auction, bids, now);
        return new MyBidSummaryDto(
            auction.Id,
            auction.Name,
            status,
            mine.Count == 0 ? 0 : mine.Max(b => b.Amount),
            highest?.Amount,
            mine.Count,
            // Leder bara medan auktionen pågår
            IsLeading: status == AuctionStatus.Ongoing && highest?.BuyerId == userId,
            IsWinner: winnerId == userId);
    }
}
