using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

// Mina auktioner och mina bud, alltid för den inloggade användaren
public static class MeEndpoints
{
    public static void MapMeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/users/me");

        group.MapGet("/auctions", async (HttpContext context, AuctionRepository auctions) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var mine = (await auctions.GetBySeller(userId.Value))
                .Select(x => AuctionRules.ToSummary(x.Auction, x.CurrentPrice, now));
            return Results.Ok(mine);
        });

        // lista med alla mina bud
        group.MapGet("/bids", async (HttpContext context, BidRepository bids) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            return Results.Ok(await bids.GetByBuyer(userId.Value));
        });
    }
}
