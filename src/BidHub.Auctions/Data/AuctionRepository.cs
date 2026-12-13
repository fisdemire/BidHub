using BidHub.Auctions.Domain;
using Microsoft.EntityFrameworkCore;

namespace BidHub.Auctions.Data;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAllAsync(AuctionStatus? status);
    Task<Auction?> GetByIdAsync(Guid id);
    void Add(Auction auction);

    /// <returns>false, если лот изменили параллельно (конфликт версий)</returns>
    Task<bool> TrySaveChangesAsync();
}

public class AuctionRepository(AuctionsDbContext db) : IAuctionRepository
{
    public async Task<List<Auction>> GetAllAsync(AuctionStatus? status)
    {
        var query = db.Auctions.AsNoTracking();
        if (status is not null)
            query = query.Where(a => a.Status == status.Value);

        return await query.OrderBy(a => a.EndsAtUtc).ToListAsync();
    }

    public Task<Auction?> GetByIdAsync(Guid id) =>
        db.Auctions.FirstOrDefaultAsync(a => a.Id == id);

    public void Add(Auction auction) => db.Auctions.Add(auction);

    public async Task<bool> TrySaveChangesAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}