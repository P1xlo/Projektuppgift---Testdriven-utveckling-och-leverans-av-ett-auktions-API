using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

// Version A: filtrering och sortering i C#, testbart utan databas
public static class AuctionQueryRules
{
    private static readonly string[] SortKeys = ["endtime", "starttime", "name", "price"];

    public static string? Validate(AuctionQuery query)
    {
        if (query.Sort is not null && !SortKeys.Contains(query.Sort.ToLowerInvariant()))
            return "Sort must be one of: endTime, startTime, name, price.";
        if (query.Order is not null && query.Order.ToLowerInvariant() is not ("asc" or "desc"))
            return "Order must be asc or desc.";
        if (query.Status is not null && TryParseStatus(query.Status) is null)
            return "Status must be notStarted, ongoing or ended.";
        return null;
    }

    public static List<AuctionSummaryDto> Apply(IEnumerable<AuctionSummaryDto> auctions, AuctionQuery query)
    {
        var result = auctions;
        if (query.Category is int category)
            result = result.Where(a => a.CategoryId == category);
        if (TryParseStatus(query.Status) is AuctionStatus status)
            result = result.Where(a => a.Status == status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim();
            result = result.Where(a => a.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (a.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        bool desc = query.Order?.ToLowerInvariant() == "desc";
        // Utan bud sorteras auktionen på sitt startpris
        var sorted = (query.Sort?.ToLowerInvariant() ?? "endtime") switch
        {
            "name" => OrderBy(result, a => a.Name, desc),
            "price" => OrderBy(result, a => a.CurrentPrice ?? a.StartPrice, desc),
            "starttime" => OrderBy(result, a => a.StartTime, desc),
            _ => OrderBy(result, a => a.EndTime, desc)
        };
        // Id som andra nyckel ger samma ordning varje gång
        return sorted.ThenBy(a => a.Id).ToList();
    }

    // Godkänner bara de tre namnen, inte siffror som "5"
    public static AuctionStatus? TryParseStatus(string? status) =>
        Enum.TryParse(status, ignoreCase: true, out AuctionStatus parsed) && Enum.IsDefined(parsed)
            && !int.TryParse(status, out _)
            ? parsed
            : null;

    private static IOrderedEnumerable<T> OrderBy<T, TKey>(IEnumerable<T> source, Func<T, TKey> key, bool desc) =>
        desc ? source.OrderByDescending(key) : source.OrderBy(key);
}
