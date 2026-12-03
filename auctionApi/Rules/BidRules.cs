namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount, decimal? highestBid = null)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        // Kontroll om budet är lägre än eller lika med högsta budet
        if (highestBid.HasValue && amount <= highestBid.Value)
           return "Bid must be higher than the current highest bid.";
        return null;
    }
}
