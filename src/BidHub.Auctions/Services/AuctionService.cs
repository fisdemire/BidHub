using BidHub.Auctions.Contracts;
using BidHub.Auctions.Data;
using BidHub.Auctions.Domain;

namespace BidHub.Auctions.Services;

public interface IAuctionService
{
    Task<List<Auction>> GetAllAsync(AuctionStatus? status);
    Task<Auction?> GetByIdAsync(Guid id);
    Task<ServiceResult<Auction>> CreateAsync(CreateAuctionRequest request);
    Task<ServiceResult<Auction>> UpdateAsync(Guid id, UpdateAuctionRequest request);
    Task<ServiceResult<Auction>> CancelAsync(Guid id);
}

public class AuctionService(IAuctionRepository repository, TimeProvider time) : IAuctionService
{
    public Task<List<Auction>> GetAllAsync(AuctionStatus? status) =>
        repository.GetAllAsync(status);

    public Task<Auction?> GetByIdAsync(Guid id) =>
        repository.GetByIdAsync(id);

    public async Task<ServiceResult<Auction>> CreateAsync(CreateAuctionRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.SellerId == Guid.Empty)
            errors["sellerId"] = ["SellerId не может быть пустым."];
        if (request.EndsAt <= time.GetUtcNow())
            errors["endsAt"] = ["Время окончания должно быть в будущем."];
        if (errors.Count > 0)
            return ServiceResult<Auction>.Invalid(errors);

        var auction = new Auction
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            StartingPrice = request.StartingPrice,
            CurrentPrice = request.StartingPrice,
            SellerId = request.SellerId,
            EndsAtUtc = request.EndsAt.UtcDateTime,
            Status = AuctionStatus.Active
        };

        repository.Add(auction);
        await repository.SaveChangesAsync();
        return ServiceResult<Auction>.Ok(auction);
    }

    public async Task<ServiceResult<Auction>> UpdateAsync(Guid id, UpdateAuctionRequest request)
    {
        if (request.EndsAt <= time.GetUtcNow())
            return ServiceResult<Auction>.Invalid(new Dictionary<string, string[]>
            {
                ["endsAt"] = ["Время окончания должно быть в будущем."]
            });

        var auction = await repository.GetByIdAsync(id);
        if (auction is null)
            return ServiceResult<Auction>.NotFound();
        if (auction.Status != AuctionStatus.Active)
            return ServiceResult<Auction>.Conflict("Изменять можно только активный лот.");

        auction.Title = request.Title;
        auction.Description = request.Description;
        auction.EndsAtUtc = request.EndsAt.UtcDateTime;
        await repository.SaveChangesAsync();
        return ServiceResult<Auction>.Ok(auction);
    }

    public async Task<ServiceResult<Auction>> CancelAsync(Guid id)
    {
        var auction = await repository.GetByIdAsync(id);
        if (auction is null)
            return ServiceResult<Auction>.NotFound();
        if (auction.Status != AuctionStatus.Active)
            return ServiceResult<Auction>.Conflict("Отменить можно только активный лот.");

        auction.Status = AuctionStatus.Cancelled;
        await repository.SaveChangesAsync();
        return ServiceResult<Auction>.Ok(auction);
    }
}