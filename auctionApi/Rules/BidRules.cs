namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount, decimal? highestBid = null)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        // Kontroll att budet är större än 0 (AV-03, AV-04)
        if (amount <= 0)
            return "Bid must be greater than 0.";
        // Kontroll om budet är lägre än eller lika med högsta budet
        if (highestBid.HasValue && amount <= highestBid.Value)
           return "Bid must be higher than the current highest bid.";
        return null;
    }

    // Kontroll att säljaren inte budar på sin egen auktion (AV-05)
    public static string? ValidateBidder(int buyerId, int sellerId)
    {
        if (buyerId == sellerId)
            return "Seller cannot bid on their own auction.";
        return null;
    }

    // Kontroll att budet läggs före auktionens sluttid (AV-07)
    public static string? ValidateBidTime(DateTimeOffset bidTime, DateTimeOffset endTime)
    {
        if (bidTime >= endTime)
            return "Auction has ended.";
        return null;
    }
}
