// Används för att ge repositoryt en anslutning
using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
namespace auctionApi.IntegrationTests;
// Integrationstester: riktig BidRepository mot riktig testdatabas.
// Här testas att SQL, regler och databas fungerar tillsammans.
public class BidRepositoryTests
{
    private readonly BidRepository repository;

    // Körs före varje test: återställer databasen och skapar repositoryt
    public BidRepositoryTests()
    {
        TestDatabase.Reset();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = TestDatabase.ConnectionString
            })
            .Build();
        repository = new BidRepository(configuration);
    }

    // Ett giltigt bud sparas i databasen
    [Fact]
    public async Task Create_ValidBid_IsSavedInDatabase()
    {
        // Act - köparen budar 150 (startpriset är 100)
        var result = await repository.Create(TestDatabase.OngoingAuctionId, 150m, TestDatabase.BuyerId);
        // Assert - inget fel och budet finns i databasen
        Assert.Null(result.Error);
        var bids = await repository.GetByAuction(TestDatabase.OngoingAuctionId);
        var bid = Assert.Single(bids);
        Assert.Equal(150m, bid.Amount);
        Assert.Equal(TestDatabase.BuyerId, bid.BuyerId);
    }

    // Ett nekat bud sparas inte (R-30)
    [Fact]
    public async Task Create_BidBelowStartPrice_IsNotSaved()
    {
        // Act - 50 är under startpriset 100
        var result = await repository.Create(TestDatabase.OngoingAuctionId, 50m, TestDatabase.BuyerId);
        // Assert - fel och inget bud i databasen
        Assert.NotNull(result.Error);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Säljaren läses från databasen och nekas (AV-05)
    [Fact]
    public async Task Create_SellerBidsOnOwnAuction_IsNotSaved()
    {
        // Act - säljaren budar på sin egen auktion
        var result = await repository.Create(TestDatabase.OngoingAuctionId, 150m, TestDatabase.SellerId);
        // Assert
        Assert.Equal("Seller cannot bid on their own auction.", result.Error);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Ett lägre bud än det högsta nekas (AV-01)
    [Fact]
    public async Task Create_LowerThanHighestBid_IsNotSaved()
    {
        // Arrange - ett första bud på 200
        await repository.Create(TestDatabase.OngoingAuctionId, 200m, TestDatabase.BuyerId);
        // Act - en annan köpare budar lägre
        var result = await repository.Create(TestDatabase.OngoingAuctionId, 150m, TestDatabase.OtherBuyerId);
        // Assert - bara det första budet finns kvar
        Assert.Equal("Bid must be higher than the current highest bid.", result.Error);
        Assert.Equal(1, TestDatabase.CountBids(TestDatabase.OngoingAuctionId));
    }

    // Bud på en avslutad auktion nekas (AV-07)
    [Fact]
    public async Task Create_AuctionHasEnded_IsNotSaved()
    {
        // Act
        var result = await repository.Create(TestDatabase.EndedAuctionId, 150m, TestDatabase.BuyerId);
        // Assert
        Assert.Equal("Auction has ended.", result.Error);
        Assert.Equal(0, TestDatabase.CountBids(TestDatabase.EndedAuctionId));
    }

    // Auktion som inte finns ger Found = false (blir 404 i API:et)
    [Fact]
    public async Task Create_AuctionDoesNotExist_ReturnsNotFound()
    {
        // Act
        var result = await repository.Create(999, 150m, TestDatabase.BuyerId);
        // Assert
        Assert.False(result.Found);
    }
}
