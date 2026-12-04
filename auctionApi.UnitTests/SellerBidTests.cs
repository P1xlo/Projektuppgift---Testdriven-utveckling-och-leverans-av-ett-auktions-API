// Hämtar projektets budregler
using SimpleAuctions.Rules;
// Hämtar xUnit för automatiska tester
using Xunit;
namespace auctionApi.UnitTests;
// Klassen innehåller tester för vem som får lägga bud
public class SellerBidTests
{
    // AV-05: Säljaren ska inte kunna buda på sin egen auktion
    [Fact]
    public void ValidateBidder_SellerBidsOnOwnAuction_ShouldReturnError()
    {
        // Arrange - budgivaren är samma person som säljaren
        int sellerId = 1;
        int buyerId = 1;
        // Act - kontrollerar budgivaren
        string? error = BidRules.ValidateBidder(buyerId, sellerId);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }
    // En annan användare än säljaren ska få buda
    [Fact]
    public void ValidateBidder_OtherUserBids_ShouldBeAccepted()
    {
        // Arrange - budgivaren är inte säljaren
        int sellerId = 1;
        int buyerId = 2;
        // Act - kontrollerar budgivaren
        string? error = BidRules.ValidateBidder(buyerId, sellerId);
        // Assert - kontrollerar att inget fel returneras
        Assert.Null(error);
    }
}
