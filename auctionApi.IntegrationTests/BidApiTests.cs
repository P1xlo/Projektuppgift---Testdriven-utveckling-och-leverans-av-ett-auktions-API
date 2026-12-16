// Används för att starta API:et i testet
using Microsoft.AspNetCore.Mvc.Testing;
// Används för att skicka JSON och läsa statuskoder
using System.Net;
using System.Net.Http.Json;
using SimpleAuctions.Models;

namespace auctionApi.IntegrationTests;

// Integrationstester för budreglerna genom hela API:et:
// HTTP-anrop -> endpoint -> budregler -> riktig MySQL-databas.
public class BidApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> factory;

    // Körs före varje test: återställer databasen och kopplar API:et till testdatabasen
    public BidApiTests(WebApplicationFactory<Program> factory)
    {
        TestDatabase.Reset();
        this.factory = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:AuctionDatabase", TestDatabase.ConnectionString));
    }

    // Skapar en egen klient (egen cookie) och loggar in, så att två köpare kan buda mot varandra
    private async Task<HttpClient> LoggedInClient(string email)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email, password = TestDatabase.Password });
        login.EnsureSuccessStatusCode();
        return client;
    }

    // Lägger ett bud på auktionen som pågår
    private static Task<HttpResponseMessage> Bid(HttpClient client, decimal amount) =>
        client.PostAsJsonAsync($"/api/auctions/{TestDatabase.OngoingAuctionId}/bids", new { amount });

    // AV-02, R-22: ett bud lika stort som det högsta nekas och sparas inte
    [Fact]
    public async Task Bid_EqualToHighestBid_ShouldReturnBadRequest_AndNotBeSaved()
    {
        // Arrange - första köparen budar 200
        var buyer = await LoggedInClient("buyer@test.se");
        var otherBuyer = await LoggedInClient("buyer2@test.se");
        Assert.Equal(HttpStatusCode.Created, (await Bid(buyer, 200)).StatusCode);

        // Act - andra köparen budar lika mycket
        var response = await Bid(otherBuyer, 200);

        // Assert - nekas och bara det första budet finns i databasen
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // AV-01, R-22: ett lägre bud nekas även via API:et
    [Fact]
    public async Task Bid_LowerThanHighestBid_ShouldReturnBadRequest_AndNotBeSaved()
    {
        // Arrange
        var buyer = await LoggedInClient("buyer@test.se");
        var otherBuyer = await LoggedInClient("buyer2@test.se");
        await Bid(buyer, 200);

        // Act
        var response = await Bid(otherBuyer, 150);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // R-22: ett högre bud godkänns och sparas (minsta möjliga höjning, 0,01)
    [Fact]
    public async Task Bid_HigherThanHighestBid_ShouldReturnCreated_AndBeSaved()
    {
        // Arrange
        var buyer = await LoggedInClient("buyer@test.se");
        var otherBuyer = await LoggedInClient("buyer2@test.se");
        await Bid(buyer, 200);

        // Act
        var response = await Bid(otherBuyer, 200.01m);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // R-14: första budet får vara exakt startpriset (gränsvärde, startpris 100)
    [Fact]
    public async Task FirstBid_EqualToStartPrice_ShouldReturnCreated()
    {
        var buyer = await LoggedInClient("buyer@test.se");

        var response = await Bid(buyer, 100);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // R-14: första budet under startpriset nekas (gränsvärde, 99,99)
    [Fact]
    public async Task FirstBid_BelowStartPrice_ShouldReturnBadRequest_AndNotBeSaved()
    {
        var buyer = await LoggedInClient("buyer@test.se");

        var response = await Bid(buyer, 99.99m);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Bud med fler än två decimaler nekas
    [Fact]
    public async Task Bid_WithThreeDecimals_ShouldReturnBadRequest_AndNotBeSaved()
    {
        var buyer = await LoggedInClient("buyer@test.se");

        var response = await Bid(buyer, 150.555m);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Bud på en auktion som inte finns: 404
    [Fact]
    public async Task Bid_AuctionDoesNotExist_ShouldReturnNotFound()
    {
        var buyer = await LoggedInClient("buyer@test.se");

        var response = await buyer.PostAsJsonAsync("/api/auctions/999/bids", new { amount = 150 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // R-55: budhistoriken visas med äldsta budet först
    [Fact]
    public async Task BidHistory_ShouldBeSortedOldestFirst()
    {
        // Arrange - två bud i ordning 150, sedan 200
        var buyer = await LoggedInClient("buyer@test.se");
        var otherBuyer = await LoggedInClient("buyer2@test.se");
        await Bid(buyer, 150);
        await Bid(otherBuyer, 200);

        // Act - budhistoriken kan läsas utan inloggning
        var response = await factory.CreateClient()
            .GetAsync($"/api/auctions/{TestDatabase.OngoingAuctionId}/bids");

        // Assert - 200 och äldsta budet först
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bids = await response.Content.ReadFromJsonAsync<List<Bid>>();
        Assert.Equal(new[] { 150m, 200m }, bids!.Select(b => b.Amount));
    }
}