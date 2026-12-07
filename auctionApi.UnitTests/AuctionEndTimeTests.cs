// Hämtar projektets modeller och regler
using SimpleAuctions.Models;
using SimpleAuctions.Rules;
// Hämtar xUnit för automatiska tester
using Xunit;
namespace auctionApi.UnitTests;
// Klassen innehåller tester för auktionens sluttid
public class AuctionEndTimeTests
{
    // Sluttiden från AV-07: auktion 2 slutade 16:02:10 UTC
    private static readonly DateTimeOffset EndTime =
        new DateTimeOffset(2026, 11, 30, 16, 2, 10, TimeSpan.Zero);

    // ---------- AV-07: Bud efter sluttiden ska nekas ----------

    // AV-07: Budet från avvikelsen, lagt 16:04:54 UTC
    [Fact]
    public void ValidateBidTime_BidAfterEndTime_ShouldReturnError()
    {
        // Arrange - budet läggs 2 min 44 s efter sluttiden
        var bidTime = new DateTimeOffset(2026, 11, 30, 16, 4, 54, TimeSpan.Zero);
        // Act - kontrollerar budets tid
        string? error = BidRules.ValidateBidTime(bidTime, EndTime);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }

    // Gränsvärde: ett bud exakt på sluttiden ska nekas (auktionen räknas som avslutad)
    [Fact]
    public void ValidateBidTime_BidExactlyAtEndTime_ShouldReturnError()
    {
        // Act - budet läggs exakt på sluttiden
        string? error = BidRules.ValidateBidTime(EndTime, EndTime);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }

    // AV-07: Bud efter sluttiden ska nekas, oavsett hur länge efter
    [Theory]
    [InlineData(1)]       // 1 sekund efter
    [InlineData(164)]     // 2 min 44 s efter (som i AV-07)
    [InlineData(3600)]    // 1 timme efter
    [InlineData(86400)]   // 1 dag efter
    public void ValidateBidTime_BidAfterEndTime_ShouldReturnError_Theory(int secondsAfterEnd)
    {
        // Arrange - budets tid räknas från sluttiden
        var bidTime = EndTime.AddSeconds(secondsAfterEnd);
        // Act - kontrollerar budets tid
        string? error = BidRules.ValidateBidTime(bidTime, EndTime);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }

    // Bud före sluttiden ska godkännas
    [Theory]
    [InlineData(1)]       // 1 sekund före (gränsvärde)
    [InlineData(60)]      // 1 minut före
    [InlineData(86400)]   // 1 dag före
    public void ValidateBidTime_BidBeforeEndTime_ShouldBeAccepted(int secondsBeforeEnd)
    {
        // Arrange - budets tid räknas från sluttiden
        var bidTime = EndTime.AddSeconds(-secondsBeforeEnd);
        // Act - kontrollerar budets tid
        string? error = BidRules.ValidateBidTime(bidTime, EndTime);
        // Assert - kontrollerar att inget fel returneras
        Assert.Null(error);
    }

    // Samma tidpunkt i en annan tidszon ska ge samma resultat
    [Fact]
    public void ValidateBidTime_BidAfterEndTimeInSwedishTime_ShouldReturnError()
    {
        // Arrange - 17:04:54 svensk tid (+01:00) är 16:04:54 UTC
        var bidTime = new DateTimeOffset(2026, 11, 30, 17, 4, 54, TimeSpan.FromHours(1));
        // Act - kontrollerar budets tid
        string? error = BidRules.ValidateBidTime(bidTime, EndTime);
        // Assert - kontrollerar att ett fel returneras
        Assert.NotNull(error);
    }

    // ---------- AV-08: Fel vinnare utses ----------

    // AV-08: Enda budet lades efter sluttiden, så ingen vinnare ska finnas
    [Fact]
    public void GetWinnerId_OnlyBidAfterEndTime_ShouldReturnNoWinner()
    {
        // Arrange - köpare 2 budar 500 kr efter sluttiden (som i AV-08)
        var lateBid = new Bid(1, 500m, EndTime.AddSeconds(164), 2, 2);
        var now = EndTime.AddHours(1);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([lateBid], EndTime, now);
        // Assert - kontrollerar att ingen vinnare utses
        Assert.Null(winnerId);
    }

    // AV-08: Ett högre bud efter sluttiden ska inte slå ett giltigt bud
    [Fact]
    public void GetWinnerId_HigherBidAfterEndTime_ShouldNotWin()
    {
        // Arrange - köpare 3 budar i tid, köpare 2 budar högre men för sent
        var validBid = new Bid(1, 300m, EndTime.AddMinutes(-10), 3, 2);
        var lateBid = new Bid(2, 500m, EndTime.AddSeconds(164), 2, 2);
        var now = EndTime.AddHours(1);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([validBid, lateBid], EndTime, now);
        // Assert - kontrollerar att köparen med det giltiga budet vinner
        Assert.Equal(3, winnerId);
    }

    // AV-08: Sena bud ska aldrig vinna, oavsett hur sent de lades
    [Theory]
    [InlineData(0)]       // exakt på sluttiden (gränsvärde)
    [InlineData(1)]       // 1 sekund efter
    [InlineData(164)]     // 2 min 44 s efter (som i AV-07)
    public void GetWinnerId_LateBid_ShouldNotWin_Theory(int secondsAfterEnd)
    {
        // Arrange - ett giltigt bud och ett högre, sent bud
        var validBid = new Bid(1, 300m, EndTime.AddSeconds(-1), 3, 2);
        var lateBid = new Bid(2, 500m, EndTime.AddSeconds(secondsAfterEnd), 2, 2);
        var now = EndTime.AddHours(1);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([validBid, lateBid], EndTime, now);
        // Assert - kontrollerar att köparen med det giltiga budet vinner
        Assert.Equal(3, winnerId);
    }

    // Högsta giltiga budet ska vinna när auktionen är slut
    [Fact]
    public void GetWinnerId_AuctionEnded_HighestValidBidShouldWin()
    {
        // Arrange - två bud före sluttiden
        var lowBid = new Bid(1, 300m, EndTime.AddMinutes(-20), 3, 2);
        var highBid = new Bid(2, 400m, EndTime.AddMinutes(-10), 4, 2);
        var now = EndTime.AddHours(1);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([lowBid, highBid], EndTime, now);
        // Assert - kontrollerar att högsta budet vinner
        Assert.Equal(4, winnerId);
    }

    // Ingen vinnare så länge auktionen pågår
    [Fact]
    public void GetWinnerId_AuctionNotEnded_ShouldReturnNoWinner()
    {
        // Arrange - ett bud, men auktionen har inte slutat än
        var bid = new Bid(1, 300m, EndTime.AddMinutes(-20), 3, 2);
        var now = EndTime.AddMinutes(-5);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([bid], EndTime, now);
        // Assert - kontrollerar att ingen vinnare utses
        Assert.Null(winnerId);
    }

    // Ingen vinnare om auktionen slutade utan bud
    [Fact]
    public void GetWinnerId_NoBids_ShouldReturnNoWinner()
    {
        // Arrange - auktionen är slut men har inga bud
        var now = EndTime.AddHours(1);
        // Act - räknar ut vinnaren
        int? winnerId = AuctionRules.GetWinnerId([], EndTime, now);
        // Assert - kontrollerar att ingen vinnare utses
        Assert.Null(winnerId);
    }
}
