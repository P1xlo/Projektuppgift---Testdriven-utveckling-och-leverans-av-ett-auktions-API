
// Används för att starta API: t under testning
using Microsoft.AspNetCore.Mvc.Testing;
// Används för att anpassa testmiljön
using Microsoft.AspNetCore.Hosting;

// Används för att kontrollera HTTP-statuskoder
using System.Net;
// Används för att skapa och köra tester
using System.Text;
using Xunit;
public class MapBidEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    // Skapar en testklient för HTTP-förfrågningar
    private readonly HttpClient _client;
    // Tar emot testmiljön xUnit
    public MapBidEndpointTests(WebApplicationFactory<Program> factory)
    {
        // Anger en påhittad databasanslutning för testet
        _client = factory.WithWebHostBuilder(builder =>
        builder.UseSetting("ConnectionStrings:AuctionDatabase",
        "Server=localhost;Database=test;User ID=test;Password=test;"))
        .CreateClient();
    }
    // Bud utan body ska ge 400, inte 500
    [Fact]
    public async Task PostBid_WithoutBody_ShouldReturnBadRequest()
    {
         // Arrange - förbereder en tom body
         var content = new StringContent("", Encoding.UTF8, "application/json");
         // Act - skickar en POST-förfrågan
         var response = await _client.PostAsync("/api/auctions/1/bids", content);
         // Assert - kontrollerar att svaret är 400
         Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
       
        