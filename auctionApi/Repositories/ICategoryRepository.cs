using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAll();

    // Används för att kontrollera kategorin innan en auktion sparas
    Task<bool> Exists(int id);
}
