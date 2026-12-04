// Hämtar projektets budregler
using SimpleAuctions.Rules;
// Hämtar xUnit för automatiska tester
using Xunit;
namespace auctionApi.UnitTests;
// Klassen innehåller tester för att ett bud måste vara större än 0
public class PositiveBidTests
{
    // AV-03: Negativa bud ska nekas
    [Theory]
    [InlineData(-100)]
    [InlineData(-0.01)]
    public void Validate_NegativeBid_ShouldReturnError(decimal amount)
    {
        // Act - kontrollerar budet
        string? error = BidRules.Validate(amount);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }
    // AV-04: Ett bud på 0 kr ska nekas
    [Fact]
    public void Validate_ZeroBid_ShouldReturnError()
    {
        // Arrange - förbereder testdata
        decimal amount = 0m;
        // Act - kontrollerar budet
        string? error = BidRules.Validate(amount);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }
    // Gränsvärde: minsta tillåtna bud är 0,01 kr
    [Fact]
    public void Validate_SmallestPositiveBid_ShouldBeAccepted()
    {
        // Arrange - förbereder testdata
        decimal amount = 0.01m;
        // Act - kontrollerar budet
        string? error = BidRules.Validate(amount);
        // Assert - kontrollerar att inget fel returneras
        Assert.Null(error);
    }
}
