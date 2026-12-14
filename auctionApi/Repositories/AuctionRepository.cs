using MySqlConnector;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    // Samma kolumner i alla frågor, så att ReadAuction alltid hittar dem
    private const string Columns = """
        a.id, a.name, a.description, a.start_price, a.start_time, a.end_time,
        a.seller_id, a.category_id, a.cancelled_at, a.cancelled_by
        """;

    // Nuvarande pris: högsta budet före sluttiden (samma regel som AV-08)
    private const string CurrentPrice = """
        (SELECT MAX(b.amount) FROM bids b
         WHERE b.auction_id = a.id AND b.time < a.end_time) AS current_price
        """;

    public async Task<List<(Auction Auction, decimal? CurrentPrice)>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns}, {CurrentPrice} FROM auctions a ORDER BY a.id;", connection);
        return await ReadWithPrice(command);
    }

    // Mina auktioner
    public async Task<List<(Auction Auction, decimal? CurrentPrice)>> GetBySeller(int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns}, {CurrentPrice} FROM auctions a WHERE a.seller_id = @seller ORDER BY a.end_time;",
            connection);
        command.Parameters.AddWithValue("@seller", sellerId);
        return await ReadWithPrice(command);
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns} FROM auctions a WHERE a.id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> Create(CreateAuctionDto data, DateTimeOffset startTime, int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO auctions (name, description, start_price, start_time, end_time, seller_id, category_id)
            VALUES (@name, @description, @startPrice, @start, @end, @seller, @category);
            """, connection);
        string name = data.Name.Trim();
        string? description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim();
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@startPrice", data.StartPrice);
        command.Parameters.AddWithValue("@start", startTime.UtcDateTime);
        command.Parameters.AddWithValue("@end", data.EndTime.UtcDateTime);
        command.Parameters.AddWithValue("@seller", sellerId);
        command.Parameters.AddWithValue("@category", data.CategoryId);
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, description, data.StartPrice,
            startTime.ToUniversalTime(), data.EndTime.ToUniversalTime(), sellerId, data.CategoryId);
    }

    // Villkoren i WHERE gör att två admins inte kan avbryta samma auktion samtidigt
    public async Task<bool> Cancel(int id, int adminId, DateTimeOffset now)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            UPDATE auctions SET cancelled_at = @now, cancelled_by = @admin
            WHERE id = @id AND cancelled_at IS NULL AND end_time > @now;
            """, connection);
        command.Parameters.AddWithValue("@now", now.UtcDateTime);
        command.Parameters.AddWithValue("@admin", adminId);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    // Version B av sortering och filtrering: i SQL
    // ORDER BY kan inte vara en parameter, därför en vitlista med fasta kolumnnamn
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["endTime"] = "a.end_time",
        ["startTime"] = "a.start_time",
        ["name"] = "a.name",
        ["price"] = "COALESCE(current_price, a.start_price)"
    };

    public async Task<List<(Auction Auction, decimal? CurrentPrice)>> Search(AuctionQuery query,
        AuctionStatus? status, DateTimeOffset now)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand { Connection = connection };
        List<string> where = [];
        if (query.Category is int category)
        {
            where.Add("a.category_id = @category");
            command.Parameters.AddWithValue("@category", category);
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Add("(a.name LIKE @search OR a.description LIKE @search)");
            // % och _ i söktexten ska tolkas som vanliga tecken
            string escaped = query.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            command.Parameters.AddWithValue("@search", $"%{escaped}%");
        }
        // Samma regler som AuctionRules.GetStatus, måste hållas i synk
        if (status is not null)
        {
            where.Add(status switch
            {
                AuctionStatus.NotStarted => "(a.cancelled_at IS NULL AND @now < a.start_time)",
                AuctionStatus.Ongoing => "(a.cancelled_at IS NULL AND @now >= a.start_time AND @now < a.end_time)",
                _ => "(a.cancelled_at IS NOT NULL OR @now >= a.end_time)"
            });
            command.Parameters.AddWithValue("@now", now.UtcDateTime);
        }
        string orderBy = SortColumns.GetValueOrDefault(query.Sort ?? "endTime", "a.end_time");
        string direction = string.Equals(query.Order, "desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
        command.CommandText = $"""
            SELECT {Columns}, {CurrentPrice} FROM auctions a
            {(where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "")}
            ORDER BY {orderBy} {direction}, a.id;
            """;
        return await ReadWithPrice(command);
    }

    private static async Task<List<(Auction, decimal?)>> ReadWithPrice(MySqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();
        List<(Auction, decimal?)> auctions = [];
        while (await reader.ReadAsync())
        {
            decimal? price = reader.IsDBNull(reader.GetOrdinal("current_price"))
                ? null : reader.GetDecimal("current_price");
            auctions.Add((ReadAuction(reader), price));
        }
        return auctions;
    }

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static Auction ReadAuction(MySqlDataReader reader)
    {
        int Ordinal(string name) => reader.GetOrdinal(name);
        return new Auction(
            reader.GetInt32("id"),
            reader.GetString("name"),
            reader.IsDBNull(Ordinal("description")) ? null : reader.GetString("description"),
            reader.GetDecimal("start_price"),
            Utc(reader.GetDateTime("start_time")),
            Utc(reader.GetDateTime("end_time")),
            reader.GetInt32("seller_id"),
            reader.IsDBNull(Ordinal("category_id")) ? null : reader.GetInt32("category_id"),
            reader.IsDBNull(Ordinal("cancelled_at")) ? null : Utc(reader.GetDateTime("cancelled_at")),
            reader.IsDBNull(Ordinal("cancelled_by")) ? null : reader.GetInt32("cancelled_by"));
    }
}
