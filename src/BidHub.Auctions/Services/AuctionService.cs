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
    Task<ServiceResult<Auction>> PlaceBidAsync(Guid id, PlaceBidRequest request);
}

public class AuctionService(IAuctionRepository repository, TimeProvider time) : IAuctionService
{
    private const string ConcurrencyMessage = "Лот был изменён другим запросом. Повторите попытку.";

    public Task<List<Auction>> GetAllAsync(AuctionStatus? status) =>
        repository.GetAllAsync(status);

    public Task<Auction?> GetByIdAsync(Guid id) =>
        repository.GetByIdAsync(id);

    public async Task<ServiceResult<Auction>> CreateAsync(CreateAuctionRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.SellerId == Guid.Empty)
            errors["sellerId"] = ["SellerId не может быть пустым."];
        if (HasMoreThanTwoDecimals(request.StartingPrice))
            errors["startingPrice"] = ["Цена должна иметь не более двух знаков после запятой."];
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
        if (!await repository.TrySaveChangesAsync())
            return ServiceResult<Auction>.Conflict(ConcurrencyMessage);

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
        if (auction.HasBids)
            return ServiceResult<Auction>.Conflict("Нельзя изменить лот, на который уже есть ставки.");

        auction.Title = request.Title;
        auction.Description = request.Description;
        auction.EndsAtUtc = request.EndsAt.UtcDateTime;

        if (!await repository.TrySaveChangesAsync())
            return ServiceResult<Auction>.Conflict(ConcurrencyMessage);

        return ServiceResult<Auction>.Ok(auction);
    }

    public async Task<ServiceResult<Auction>> CancelAsync(Guid id)
    {
        var auction = await repository.GetByIdAsync(id);
        if (auction is null)
            return ServiceResult<Auction>.NotFound();
        if (auction.Status != AuctionStatus.Active)
            return ServiceResult<Auction>.Conflict("Отменить можно только активный лот.");
        if (auction.HasBids)
            return ServiceResult<Auction>.Conflict("Нельзя отменить лот, на который уже есть ставки.");

        auction.Status = AuctionStatus.Cancelled;

        if (!await repository.TrySaveChangesAsync())
            return ServiceResult<Auction>.Conflict(ConcurrencyMessage);

        return ServiceResult<Auction>.Ok(auction);
    }

    public async Task<ServiceResult<Auction>> PlaceBidAsync(Guid id, PlaceBidRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BidderId == Guid.Empty)
            errors["bidderId"] = ["BidderId не может быть пустым."];
        if (HasMoreThanTwoDecimals(request.Amount))
            errors["amount"] = ["Сумма должна иметь не более двух знаков после запятой."];
        if (errors.Count > 0)
            return ServiceResult<Auction>.Invalid(errors);

        var auction = await repository.GetByIdAsync(id);
        if (auction is null)
            return ServiceResult<Auction>.NotFound();
        
        if (auction.SellerId == request.BidderId)
            return ServiceResult<Auction>.Invalid(new Dictionary<string, string[]>
            {
                ["bidderId"] = ["Продавец не может делать ставки на свой лот."]
            });

        if (auction.Status != AuctionStatus.Active)
            return ServiceResult<Auction>.Conflict("Ставки принимаются только на активный лот.");
        if (auction.EndsAtUtc <= time.GetUtcNow().UtcDateTime)
            return ServiceResult<Auction>.Conflict("Торги по этому лоту завершены.");
        if (request.Amount <= auction.CurrentPrice)
            return ServiceResult<Auction>.Conflict(
                $"Ставка должна быть выше текущей цены ({auction.CurrentPrice}).");

        auction.CurrentPrice = request.Amount;
        auction.CurrentBidderId = request.BidderId;

        if (!await repository.TrySaveChangesAsync())
            return ServiceResult<Auction>.Conflict(ConcurrencyMessage);

        return ServiceResult<Auction>.Ok(auction);
    }

    private static bool HasMoreThanTwoDecimals(decimal value) =>
        decimal.Round(value, 2) != value;
}