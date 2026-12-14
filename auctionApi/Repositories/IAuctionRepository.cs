using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    // Alla auktioner med nuvarande pris (högsta budet före sluttiden, AV-08)
    Task<List<(Auction Auction, decimal? CurrentPrice)>> GetAll();

    // Mina auktioner
    Task<List<(Auction Auction, decimal? CurrentPrice)>> GetBySeller(int sellerId);

    Task<Auction?> GetById(int id);

    Task<Auction> Create(CreateAuctionDto data, DateTimeOffset startTime, int sellerId);

    // Admin avbryter, false om auktionen redan är avbruten eller avslutad
    Task<bool> Cancel(int id, int adminId, DateTimeOffset now);

    // Sortering och filtrering i SQL (version B)
    Task<List<(Auction Auction, decimal? CurrentPrice)>> Search(AuctionQuery query,
        AuctionStatus? status, DateTimeOffset now);
}
