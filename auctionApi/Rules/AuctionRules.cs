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
}
