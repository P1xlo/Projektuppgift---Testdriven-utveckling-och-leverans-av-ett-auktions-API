using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmail(string email);

    Task<User?> GetById(int id);

    Task<User> Create(String email, string passwordHash);
}