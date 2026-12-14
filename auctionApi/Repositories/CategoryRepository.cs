using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class CategoryRepository(IConfiguration configuration) : ICategoryRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Category>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT id, name FROM categories ORDER BY name;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Category> categories = [];
        while (await reader.ReadAsync())
            categories.Add(new Category(reader.GetInt32("id"), reader.GetString("name")));
        return categories;
    }

    public async Task<bool> Exists(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT 1 FROM categories WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteScalarAsync() is not null;
    }
}
