using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface IBidRepository
{
    Task<List<Bid>> GetByAuction(int auctionId);

    Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId);
}