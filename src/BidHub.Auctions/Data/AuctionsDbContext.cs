using BidHub.Auctions.Domain;
using Microsoft.EntityFrameworkCore;

namespace BidHub.Auctions.Data;

public class AuctionsDbContext(DbContextOptions<AuctionsDbContext> options) : DbContext(options)
{
    public DbSet<Auction> Auctions => Set<Auction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Auction>(e =>
        {
            e.Property(a => a.Title).HasMaxLength(200);
            e.Property(a => a.Description).HasMaxLength(2000);
            e.Property(a => a.StartingPrice).HasPrecision(18, 2);
            e.Property(a => a.CurrentPrice).HasPrecision(18, 2);
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.Version).IsRowVersion();
        });
    }
}