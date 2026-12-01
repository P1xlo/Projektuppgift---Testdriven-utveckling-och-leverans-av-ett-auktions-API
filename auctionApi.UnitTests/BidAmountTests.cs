
// Hämtar projektets budregler
using SimpleAuctions.Rules;
// Hämtar xUnit för automatiska tester
using Xunit;
namespace auctionApi.UnitTests;
// klassen innehåller tester för budbelopp
public class BidAmountTests
{
    // AV-001: Ett lägre bud ska nekas
    [Fact]
    public void Validate_LowerBid_ShouldReturnError()
    {
        // Arrange - förbereder testdata
        decimal highestBid = 1500m;
        decimal amount = 500m;
        // Act - kontroll budet
        string? error = BidRules.Validate(amount, highestBid);
        // Assert - kontroll att ett fel returneras
        Assert.NotNull(error);
    }
}