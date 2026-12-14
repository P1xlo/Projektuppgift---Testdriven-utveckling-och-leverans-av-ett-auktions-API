namespace SimpleAuctions.DTOs;

public record AuctionQuery(
    string? Search = null,
    int? Category = null,
    string? Status = null,
    string? Sort = null,
    string? Order = null);
