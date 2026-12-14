namespace SimpleAuctions.Rules;

public static class BidRules
{
    // startPrice har standardvärdet 0 så att befintliga tester och anrop fungerar som förut
    public static string? Validate(decimal amount, decimal? highestBid = null, decimal startPrice = 0)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        // Kontroll att budet är större än 0 (AV-03, AV-04)
        if (amount <= 0)
            return "Bid must be greater than 0.";
        // Första budet måste vara minst startpriset
        if (!highestBid.HasValue && amount < startPrice)
            return "Bid must be at least the start price.";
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

    // Bud får bara läggas när auktionen pågår: inte avbruten, påbörjad och inte avslutad
    public static string? ValidateAuctionOpen(DateTimeOffset bidTime, DateTimeOffset startTime,
        DateTimeOffset endTime, DateTimeOffset? cancelledAt)
    {
        if (cancelledAt is not null)
            return "Auction has been cancelled.";
        if (bidTime < startTime)
            return "Auction has not started.";
        return ValidateBidTime(bidTime, endTime);
    }
}
