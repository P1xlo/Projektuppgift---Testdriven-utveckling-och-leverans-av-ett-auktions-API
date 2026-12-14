using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class BidEndpoints
{
    public static void MapBidEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions/{id:int}/bids");
        // Logiken ligger i egna metoder så att den kan testas direkt
        group.MapGet("", GetBidsAsync);
        group.MapPost("", CreateBidAsync);
    }

    // Visar alla bud för en auktion
    public static async Task<IResult> GetBidsAsync(int id, IAuctionRepository auctions, IBidRepository bids)
    {
        // Auktionen måste finnas, annars 404
        if (await auctions.GetById(id) is null) return Results.NotFound();
        // Returnerar auktionens bud
        return Results.Ok(await bids.GetByAuction(id));
    }

    // Lägger ett bud som inloggad användare
    public static async Task<IResult> CreateBidAsync(int id, CreateBidDto data, HttpContext context,
        IBidRepository repository)
    {
        // Köparen tas från sessionen, aldrig från klienten
        int? buyerId = context.Session.GetInt32("UserId");
        // Inte inloggad: 401
        if (buyerId is null) return Results.Unauthorized();
        // Repositoryt kontrollerar budreglerna och sparar budet
        var result = await repository.Create(id, data.Amount, buyerId.Value);
        // Auktionen finns inte: 404
        if (!result.Found) return Results.NotFound();
        // En budregel nekade budet: 400 med felmeddelandet
        if (result.Error is not null) return Results.BadRequest(new { message = result.Error });
        // Budet sparades: 201
        return Results.Created($"/api/auctions/{id}/bids", result.Bid);
    }
}
