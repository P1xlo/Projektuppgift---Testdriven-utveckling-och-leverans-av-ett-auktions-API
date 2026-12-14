// Används för HttpContext och resultat från endpoints
using Microsoft.AspNetCore.Http;
// Används för att skapa fejkade repositories
using NSubstitute;
// Projektets klasser
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;
namespace auctionApi.UnitTests;
// Testar bud-endpoints med fejkade repositories (NSubstitute).
// Ingen databas behövs, vi bestämmer själva vad repositoryt svarar.
public class BidEndpointsMockTests
{
    // Skapar en HttpContext med en fejkad session.
    // Om userId anges låtsas vi att användaren är inloggad.
    private static HttpContext CreateContext(int? userId)
    {
        var context = new DefaultHttpContext();
        context.Session = new FakeSession();
        if (userId is not null)
            context.Session.SetInt32("UserId", userId.Value);
        return context;
    }

    // En auktion som används som testdata
    private static Auction CreateAuction(int id) => new(id, "Laptop", null, 0m,
        DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), 1, null);

    // Inte inloggad: 401 och inget bud skickas till repositoryt
    [Fact]
    public async Task CreateBid_NotLoggedIn_ShouldReturnUnauthorized()
    {
        // Arrange - ingen användare i sessionen
        var repository = Substitute.For<IBidRepository>();
        var context = CreateContext(null);
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(500m), context, repository);
        // Assert - 401 och repositoryt anropas aldrig
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
        await repository.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<decimal>(), Arg.Any<int>());
    }

    // Giltigt bud: 201 och köparens id tas från sessionen
    [Fact]
    public async Task CreateBid_ValidBid_ShouldReturnCreated()
    {
        // Arrange - användare 7 är inloggad och repositoryt sparar budet
        var repository = Substitute.For<IBidRepository>();
        var bid = new Bid(10, 500m, DateTimeOffset.UtcNow, 7, 1);
        repository.Create(1, 500m, 7).Returns(Task.FromResult<(Bid?, string?, bool)>((bid, null, true)));
        var context = CreateContext(7);
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(500m), context, repository);
        // Assert - 201, rätt bud i svaret och rätt köpare skickades vidare
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);
        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(bid, Assert.IsType<Bid>(body.Value));
        await repository.Received(1).Create(1, 500m, 7);
    }

    // Auktionen finns inte: 404
    [Fact]
    public async Task CreateBid_AuctionDoesNotExist_ShouldReturnNotFound()
    {
        // Arrange - repositoryt svarar att auktionen saknas
        var repository = Substitute.For<IBidRepository>();
        repository.Create(99, 500m, 7).Returns(Task.FromResult<(Bid?, string?, bool)>((null, "Auction not found.", false)));
        var context = CreateContext(7);
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.CreateBidAsync(99, new CreateBidDto(500m), context, repository);
        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, status.StatusCode);
    }

    // En budregel nekar budet: 400
    [Fact]
    public async Task CreateBid_RuleError_ShouldReturnBadRequest()
    {
        // Arrange - repositoryt svarar med ett regelfel
        var repository = Substitute.For<IBidRepository>();
        repository.Create(1, 0m, 7).Returns(Task.FromResult<(Bid?, string?, bool)>((null, "Bid must be greater than 0.", true)));
        var context = CreateContext(7);
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(0m), context, repository);
        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    // Budlista för en auktion som inte finns: 404 och inga bud hämtas
    [Fact]
    public async Task GetBids_AuctionDoesNotExist_ShouldReturnNotFound()
    {
        // Arrange - auktionen finns inte
        var auctions = Substitute.For<IAuctionRepository>();
        var bids = Substitute.For<IBidRepository>();
        auctions.GetById(99).Returns(Task.FromResult<Auction?>(null));
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.GetBidsAsync(99, auctions, bids);
        // Assert - 404 och budlistan hämtas aldrig
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, status.StatusCode);
        await bids.DidNotReceive().GetByAuction(Arg.Any<int>());
    }

    // Budlista för en auktion som finns: 200 med buden
    [Fact]
    public async Task GetBids_AuctionExists_ShouldReturnOk()
    {
        // Arrange - auktionen finns och har ett bud
        var auctions = Substitute.For<IAuctionRepository>();
        var bids = Substitute.For<IBidRepository>();
        var list = new List<Bid> { new(10, 500m, DateTimeOffset.UtcNow, 7, 1) };
        auctions.GetById(1).Returns(Task.FromResult<Auction?>(CreateAuction(1)));
        bids.GetByAuction(1).Returns(Task.FromResult(list));
        // Act - anropar endpointen direkt
        IResult result = await BidEndpoints.GetBidsAsync(1, auctions, bids);
        // Assert - 200 och samma lista som repositoryt gav
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(list, body.Value);
    }
}
