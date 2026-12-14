using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration) : IBidRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM bids
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);
        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    public async Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        // Budets tid, används både för kontrollen och när budet sparas
        var now = DateTimeOffset.UtcNow;
        decimal startPrice;
        await using (var command = new MySqlCommand("""
            SELECT seller_id, start_price, start_time, end_time, cancelled_at
            FROM auctions WHERE id = @id;
            """, connection))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            // Ingen rad betyder att auktionen inte finns
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return (null, "Auction not found.", false);
            int sellerId = reader.GetInt32("seller_id");
            startPrice = reader.GetDecimal("start_price");
            var startTime = Utc(reader.GetDateTime("start_time"));
            var endTime = Utc(reader.GetDateTime("end_time"));
            DateTimeOffset? cancelledAt = reader.IsDBNull(reader.GetOrdinal("cancelled_at"))
                ? null : Utc(reader.GetDateTime("cancelled_at"));
            // Säljaren får inte buda på sin egen auktion (AV-05)
            string? bidderError = BidRules.ValidateBidder(buyerId, sellerId);
            if (bidderError is not null)
                return (null, bidderError, true);
            // Auktionen måste pågå: inte avbruten, påbörjad och före sluttiden (AV-07)
            string? openError = BidRules.ValidateAuctionOpen(now, startTime, endTime, cancelledAt);
            if (openError is not null)
                return (null, openError, true);
        }
        // Hämtar det högsta budet för auktionen
        await using var highestCommand = new MySqlCommand(
            "SELECT MAX(amount) FROM bids WHERE auction_id = @id;",
            connection);
        // Anger vilken auktion vi kontrollerar
        highestCommand.Parameters.AddWithValue("@id", auctionId);
        // Hämtar resultatet från databasen
        var result = await highestCommand.ExecuteScalarAsync();
        // om inga bud finns blir highestBid null
        decimal? highestBid = result is DBNull || result is null
          ? null
          : Convert.ToDecimal(result);

        string? error = BidRules.Validate(amount, highestBid, startPrice);
        if (error is not null)
            return (null, error, true);

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, true);
    }

    // Mina bud: alla bud som användaren har lagt
    public async Task<List<Bid>> GetByBuyer(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM bids
            WHERE buyer_id = @buyer ORDER BY time DESC, id DESC;
            """, connection);
        command.Parameters.AddWithValue("@buyer", buyerId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                Utc(reader.GetDateTime("time")), reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
