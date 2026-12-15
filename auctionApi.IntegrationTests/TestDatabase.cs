// Används för att hasha lösenord som API:et gör
using Microsoft.AspNetCore.Identity;
// Används för att prata med MySQL
using MySqlConnector;
using SimpleAuctions.Models;

// Alla tester använder samma testdatabas, så de får inte köras samtidigt
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace auctionApi.IntegrationTests;

// Hjälpklass för testdatabasen.
// Återställer databasen till känd testdata före varje test.
public static class TestDatabase
{
    // Lösenordet som alla testanvändare har
    public const string Password = "Losen123!";

    // Kända id:n i testdatan
    public const int SellerId = 1;
    public const int BuyerId = 2;
    public const int OtherBuyerId = 3;
    public const int OngoingAuctionId = 1;   // pågår, startpris 100
    public const int EndedAuctionId = 2;     // har redan slutat

    // Anslutningen hämtas från en miljövariabel, inte från koden (inga lösenord i repot)
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__AuctionTestDatabase")
        ?? throw new InvalidOperationException(
            "Sätt miljövariabeln ConnectionStrings__AuctionTestDatabase till testdatabasen.");

    // Tömmer tabellerna och lägger in samma testdata varje gång
    public static void Reset()
    {
        // Säkerhetskontroll: töm bara en lokal testdatabas, aldrig en riktig databas
        var server = new MySqlConnectionStringBuilder(ConnectionString).Server;
        if (server != "127.0.0.1" && server != "localhost")
            throw new InvalidOperationException(
                "Testerna får bara köras mot en lokal testdatabas, inte mot " + server);

        using var connection = new MySqlConnection(ConnectionString);
        connection.Open();

        // Samma hash-funktion som API:et använder vid registrering
        string hash = new PasswordHasher<User>().HashPassword(new User(0, "", ""), Password);
        var now = DateTime.UtcNow;

        using var command = new MySqlCommand("""
            DELETE FROM bids;
            DELETE FROM auctions;
            DELETE FROM users;

            INSERT INTO users (id, email, password_hash, is_admin) VALUES
                (1, 'seller@test.se', @hash, 0),
                (2, 'buyer@test.se', @hash, 0),
                (3, 'buyer2@test.se', @hash, 0);

            INSERT INTO auctions (id, name, start_price, start_time, end_time, seller_id) VALUES
                (1, 'Laptop', 100, @hourAgo, @inOneHour, 1),
                (2, 'Mobil', 0, @twoHoursAgo, @hourAgo, 1);
            """, connection);
        command.Parameters.AddWithValue("@hash", hash);
        command.Parameters.AddWithValue("@twoHoursAgo", now.AddHours(-2));
        command.Parameters.AddWithValue("@hourAgo", now.AddHours(-1));
        command.Parameters.AddWithValue("@inOneHour", now.AddHours(1));
        command.ExecuteNonQuery();
    }

    // Räknar hur många bud som finns sparade på en auktion
    public static int CountBids(int auctionId)
    {
        using var connection = new MySqlConnection(ConnectionString);
        connection.Open();
        using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM bids WHERE auction_id = @id;", connection);
        command.Parameters.AddWithValue("@id", auctionId);
        return Convert.ToInt32(command.ExecuteScalar());
    }
}
