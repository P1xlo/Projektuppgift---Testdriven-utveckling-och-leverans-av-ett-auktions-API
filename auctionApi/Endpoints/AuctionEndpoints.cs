using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");

        // Hämta alla, filtrera och sortera i C# med AuctionQueryRules
        group.MapGet("", async ([AsParameters] AuctionQuery query, AuctionRepository repository) =>
        {
            string? error = AuctionQueryRules.Validate(query);
            if (error is not null) return Results.BadRequest(new { message = error });
            var now = DateTimeOffset.UtcNow;
            var summaries = (await repository.GetAll())
                .Select(x => AuctionRules.ToSummary(x.Auction, x.CurrentPrice, now));
            return Results.Ok(AuctionQueryRules.Apply(summaries, query));
        });

        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            var now = DateTimeOffset.UtcNow;
            // Bara bud före sluttiden räknas som pris och vinnare (AV-08)
            var highest = AuctionRules.GetHighestValidBid(history, auction.EndTime);
            var status = AuctionRules.GetStatus(auction, now);
            return Results.Ok(new
            {
                auction.Id, auction.Name, auction.Description, auction.StartPrice,
                auction.StartTime, auction.EndTime, auction.SellerId, auction.CategoryId,
                status,
                ended = status == Models.AuctionStatus.Ended,
                cancelled = auction.CancelledAt is not null,
                currentPrice = highest?.Amount,
                winnerId = AuctionRules.GetWinnerId(auction, history, now),
                bids = history
            });
        });

        group.MapPost("", async (CreateAuctionDto data, HttpContext context,
            AuctionRepository repository, CategoryRepository categories) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            string? error = AuctionRules.ValidateNew(data, now);
            if (error is not null) return Results.BadRequest(new { message = error });
            // Kontrollera att den finns innan auktionen sparas
            if (data.CategoryId is int categoryId && !await categories.Exists(categoryId))
                return Results.BadRequest(new { message = "Category does not exist." });
            var auction = await repository.Create(data, data.StartTime ?? now, sellerId.Value);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });

        // Admin avbryter en auktion, kontrollen görs direkt i endpointen
        group.MapPost("/{id:int}/cancel", async (int id, HttpContext context,
            UserRepository users, AuctionRepository auctions) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            // Rollen läses från databasen vid varje anrop, inte från klienten
            var user = await users.GetById(userId.Value);
            if (user is null) return Results.Unauthorized();
            if (!user.IsAdmin) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var now = DateTimeOffset.UtcNow;
            string? error = AuctionRules.ValidateCancel(auction, now);
            if (error is not null) return Results.BadRequest(new { message = error });
            // false betyder att någon annan hann avbryta den, eller att den hann ta slut
            if (!await auctions.Cancel(id, user.Id, now))
                return Results.BadRequest(new { message = "Auction could not be cancelled." });
            return Results.NoContent();
        });
    }
}
