// Används för att starta API:et i testet
using Microsoft.AspNetCore.Mvc.Testing;
// Används för att skicka JSON och läsa statuskoder
using System.Net;
using System.Net.Http.Json;
namespace auctionApi.IntegrationTests;
// AV-09: tester för begränsningen av inloggningsförsök och kravet på lösenordslängd.
public class LoginRateLimitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    // Körs före varje test: ny databas och ny server, så att räknaren börjar om på noll
    public LoginRateLimitTests(WebApplicationFactory<Program> factory)
    {
        TestDatabase.Reset();
        client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:AuctionDatabase", TestDatabase.ConnectionString);
            // Samma gräns som i produktion (Development har en högre gräns för Postman)
            builder.UseSetting("RateLimiting:LoginPermitLimit", "5");
        }).CreateClient();
    }

    private Task<HttpResponseMessage> Login(string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email = "buyer@test.se", password });

    // Fem felaktiga försök ger 401, det sjätte stoppas med 429
    [Fact]
    public async Task Login_SixWrongPasswords_SixthShouldReturnTooManyRequests()
    {
        // Act + Assert - de fem första släpps igenom
        for (int i = 1; i <= 5; i++)
        {
            var response = await Login($"FelLosen{i}!");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        // Act - sjätte försöket inom samma minut
        var blocked = await Login("FelLosen6!");
        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    // Även rätt lösenord stoppas när gränsen är nådd, annars kan gissningen fortsätta
    [Fact]
    public async Task Login_CorrectPasswordAfterLimit_ShouldReturnTooManyRequests()
    {
        for (int i = 1; i <= 5; i++)
            await Login($"FelLosen{i}!");
        var response = await Login(TestDatabase.Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    // Lösenord kortare än 8 tecken nekas vid registrering
    [Theory]
    [InlineData("1")]
    [InlineData("1234567")]
    public async Task Register_ShortPassword_ShouldReturnBadRequest(string password)
    {
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = "ny@test.se", password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Exakt 8 tecken godkänns (gränsvärde)
    [Fact]
    public async Task Register_EightCharacterPassword_ShouldReturnCreated()
    {
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = "ny@test.se", password = "12345678" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
