using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace auctionApi.UnitTests;

public class NewFeatureRulesTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private static Auction MakeAuction(int id = 1, decimal startPrice = 0, DateTimeOffset? cancelledAt = null,
        int? categoryId = null) =>
        new(id, $"Auktion {id}", null, startPrice, Start, End, 99, categoryId, cancelledAt);

    // Status

    [Theory]
    [InlineData(-1, AuctionStatus.NotStarted)]   // 1 s före start
    [InlineData(0, AuctionStatus.Ongoing)]       // exakt på start
    [InlineData(60, AuctionStatus.Ongoing)]
    public void GetStatus_AroundStartTime(int secondsFromStart, AuctionStatus expected)
    {
        // Act
        var status = AuctionRules.GetStatus(Start, End, null, Start.AddSeconds(secondsFromStart));

        // Assert
        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData(-1, AuctionStatus.Ongoing)]  // 1 s före slut
    [InlineData(0, AuctionStatus.Ended)]     // exakt på sluttiden, samma gräns som AV-07
    [InlineData(1, AuctionStatus.Ended)]
    public void GetStatus_AroundEndTime(int secondsFromEnd, AuctionStatus expected)
    {
        // Act
        var status = AuctionRules.GetStatus(Start, End, null, End.AddSeconds(secondsFromEnd));

        // Assert
        Assert.Equal(expected, status);
    }

    [Fact]
    public void GetStatus_Cancelled_ShouldBeEnded()
    {
        // Act
        var status = AuctionRules.GetStatus(Start, End, Start.AddHours(1), Start.AddHours(2));

        // Assert
        Assert.Equal(AuctionStatus.Ended, status);
    }

    // Startpris

    [Theory]
    [InlineData(99.99, false)]
    [InlineData(100, true)]   // exakt startpriset godkänns
    [InlineData(100.01, true)]
    public void Validate_FirstBid_ComparedToStartPrice(decimal amount, bool accepted)
    {
        // Act
        string? error = BidRules.Validate(amount, highestBid: null, startPrice: 100);

        // Assert
        Assert.Equal(accepted, error is null);
    }

    [Fact]
    public void Validate_StartPriceIgnoredWhenBidsExist()
    {
        // Act: högsta budet 150 är redan över startpriset
        string? error = BidRules.Validate(160, highestBid: 150, startPrice: 100);

        // Assert
        Assert.Null(error);
    }

    // Bud på auktion som inte pågår

    [Fact]
    public void ValidateAuctionOpen_BeforeStart_ShouldReturnError()
    {
        // Act
        string? error = BidRules.ValidateAuctionOpen(Start.AddSeconds(-1), Start, End, null);

        // Assert
        Assert.Equal("Auction has not started.", error);
    }

    [Fact]
    public void ValidateAuctionOpen_Cancelled_ShouldReturnError()
    {
        // Act
        string? error = BidRules.ValidateAuctionOpen(Start.AddHours(2), Start, End, Start.AddHours(1));

        // Assert
        Assert.Equal("Auction has been cancelled.", error);
    }

    // Avbryta

    [Fact]
    public void GetWinnerId_CancelledAuction_ShouldHaveNoWinner()
    {
        // Arrange
        var auction = MakeAuction(cancelledAt: Start.AddHours(1));
        List<Bid> bids = [new(1, 500, Start.AddMinutes(30), 2, 1)];

        // Act
        int? winner = AuctionRules.GetWinnerId(auction, bids, End.AddDays(1));

        // Assert
        Assert.Null(winner);
    }

    [Fact]
    public void ValidateCancel_AlreadyEnded_ShouldReturnError()
    {
        // Act
        string? error = AuctionRules.ValidateCancel(MakeAuction(), End);

        // Assert
        Assert.Equal("Auction has already ended.", error);
    }

    // Ny auktion

    [Fact]
    public void ValidateNew_NegativeStartPrice_ShouldReturnError()
    {
        // Arrange
        var data = new CreateAuctionDto("Lampa", End, StartPrice: -1);

        // Act
        string? error = AuctionRules.ValidateNew(data, Start);

        // Assert
        Assert.NotNull(error);
    }

    [Fact]
    public void ValidateNew_StartTimeAfterEndTime_ShouldReturnError()
    {
        // Arrange
        var data = new CreateAuctionDto("Lampa", End, StartTime: End.AddHours(1));

        // Act
        string? error = AuctionRules.ValidateNew(data, Start);

        // Assert
        Assert.NotNull(error);
    }

    // Sortering och filtrering

    private static List<AuctionSummaryDto> Summaries() =>
    [
        AuctionRules.ToSummary(MakeAuction(1, startPrice: 50, categoryId: 1) with { Name = "Röd lampa" }, 300, Start.AddHours(1)),
        AuctionRules.ToSummary(MakeAuction(2, startPrice: 200, categoryId: 2) with { Name = "Soffa" }, null, Start.AddHours(1)),
        AuctionRules.ToSummary(MakeAuction(3, startPrice: 10, categoryId: 1) with { Name = "Blå lampa" }, 100, Start.AddHours(1))
    ];

    [Fact]
    public void Apply_SortByPriceDesc_UsesStartPriceWhenNoBids()
    {
        // Act
        var result = AuctionQueryRules.Apply(Summaries(), new AuctionQuery(Sort: "price", Order: "desc"));

        // Assert: 300, 200 (startpris), 100
        Assert.Equal([1, 2, 3], result.Select(a => a.Id));
    }

    [Fact]
    public void Apply_FilterCategoryAndSearch()
    {
        // Act
        var result = AuctionQueryRules.Apply(Summaries(), new AuctionQuery(Search: "LAMPA", Category: 1, Sort: "name"));

        // Assert
        Assert.Equal([3, 1], result.Select(a => a.Id));
    }

    [Theory]
    [InlineData("price; DROP TABLE auctions", null, null)]
    [InlineData(null, "up", null)]
    [InlineData(null, null, "5")]
    [InlineData(null, null, "cancelled")]
    public void Validate_UnknownQueryValues_ShouldReturnError(string? sort, string? order, string? status)
    {
        // Act
        string? error = AuctionQueryRules.Validate(new AuctionQuery(Sort: sort, Order: order, Status: status));

        // Assert
        Assert.NotNull(error);
    }

    // Mina bud

    [Fact]
    public void Summarize_MyLateBid_DoesNotMakeMeWinner()
    {
        // Arrange: mitt bud 1 s efter sluttid, annan köpares bud före (AV-08)
        List<Bid> bids =
        [
            new(1, 100, End.AddSeconds(-60), 2, 1),
            new(2, 900, End.AddSeconds(1), 7, 1)
        ];

        // Act
        var summary = MyBidsRules.Summarize(7, MakeAuction(), bids, End.AddDays(1));

        // Assert
        Assert.False(summary.IsWinner);
        Assert.Equal(100, summary.CurrentPrice);
    }

    [Fact]
    public void Summarize_MyHighestBidWhileOngoing_IsLeading()
    {
        // Arrange
        List<Bid> bids = [new(1, 100, Start.AddMinutes(1), 2, 1), new(2, 150, Start.AddMinutes(2), 7, 1)];

        // Act
        var summary = MyBidsRules.Summarize(7, MakeAuction(), bids, Start.AddHours(1));

        // Assert
        Assert.True(summary.IsLeading);
        Assert.False(summary.IsWinner);
    }
}
