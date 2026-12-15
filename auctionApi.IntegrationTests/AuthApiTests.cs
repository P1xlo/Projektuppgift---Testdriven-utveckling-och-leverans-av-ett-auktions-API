// Används för att starta API:et i testet
using Microsoft.AspNetCore.Mvc.Testing;
// Används för att skicka JSON och läsa statuskoder
using System.Net;
using System.Net.Http.Json;
namespace auctionApi.IntegrationTests;
// API-tester för inloggning, utloggning och behörighet.
// Hela API:et startas och anropas med riktiga HTTP-anrop, som i Postman.
public class AuthApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    // Körs före varje test: återställer databasen och skapar en ny klient (ny cookie)
    public AuthApiTests(WebApplicationFactory<Program> factory)
    {
        TestDatabase.Reset();
        client = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:AuctionDatabase", TestDatabase.ConnectionString))
            .CreateClient();
    }

    // Loggar in, klienten sparar sessionscookien automatiskt
    private Task<HttpResponseMessage> Login(string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    // Rätt lösenord: 200
    [Fact]
    public async Task Login_CorrectPassword_ShouldReturnOk()
    {
        var response = await Login("buyer@test.se", TestDatabase.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Fel lösenord: 401
    [Fact]
    public async Task Login_WrongPassword_ShouldReturnUnauthorized()
    {
        var response = await Login("buyer@test.se", "FelLosen!");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Inloggad kan lägga bud: 201 (tillåten åtkomst)
    [Fact]
    public async Task Bid_LoggedIn_ShouldReturnCreated()
    {
        // Arrange
        await Login("buyer@test.se", TestDatabase.Password);
        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/auctions/{TestDatabase.OngoingAuctionId}/bids", new { amount = 150 });
        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Inte inloggad kan inte skapa auktion: 401 (nekad åtkomst)
    [Fact]
    public async Task CreateAuction_NotLoggedIn_ShouldReturnUnauthorized()
    {
        // Act - ingen inloggning först
        var response = await client.PostAsJsonAsync("/api/auctions",
            new { name = "Cykel", endTime = DateTimeOffset.UtcNow.AddDays(1) });
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Efter utloggning fungerar inte sessionen längre: 401
    [Fact]
    public async Task Logout_ThenBid_ShouldReturnUnauthorized()
    {
        // Arrange - logga in och sedan ut
        await Login("buyer@test.se", TestDatabase.Password);
        var logout = await client.DeleteAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        // Act - försök buda med samma klient
        var response = await client.PostAsJsonAsync(
            $"/api/auctions/{TestDatabase.OngoingAuctionId}/bids", new { amount = 150 });
        // Assert - nekas och inget bud sparas
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Egen användarprofil: 200
    [Fact]
    public async Task GetUser_OwnProfile_ShouldReturnOk()
    {
        await Login("buyer@test.se", TestDatabase.Password);
        var response = await client.GetAsync($"/api/users/{TestDatabase.BuyerId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Någon annans profil: 403 (inloggad men inte tillåten)
    [Fact]
    public async Task GetUser_OtherUsersProfile_ShouldReturnForbidden()
    {
        await Login("buyer@test.se", TestDatabase.Password);
        var response = await client.GetAsync($"/api/users/{TestDatabase.SellerId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
