namespace BidHub.Auctions.Domain;

public class Auction
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public decimal StartingPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public Guid SellerId { get; set; }
    public Guid? CurrentBidderId { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public AuctionStatus Status { get; set; } = AuctionStatus.Active;
    public uint Version { get; set; }

    public bool HasBids => CurrentBidderId is not null;
}