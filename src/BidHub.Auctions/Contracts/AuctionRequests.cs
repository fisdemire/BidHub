using System.ComponentModel.DataAnnotations;

namespace BidHub.Auctions.Contracts;

public record CreateAuctionRequest(
    [Required, StringLength(200)] string Title,
    [StringLength(2000)] string? Description,
    [Range(0.01, 1_000_000_000)] decimal StartingPrice,
    Guid SellerId,
    DateTimeOffset EndsAt);

public record UpdateAuctionRequest(
    [Required, StringLength(200)] string Title,
    [StringLength(2000)] string? Description,
    DateTimeOffset EndsAt);

public record PlaceBidRequest(
    Guid BidderId,
    [Range(0.01, 1_000_000_000)] decimal Amount);