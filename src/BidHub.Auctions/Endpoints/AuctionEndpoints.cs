using BidHub.Auctions.Contracts;
using BidHub.Auctions.Domain;
using BidHub.Auctions.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BidHub.Auctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auctions").WithTags("Auctions");
    
        group.MapGet("/", GetAll);
        group.MapGet("/{id:guid}", GetById);
        group.MapPost("/", Create);
        group.MapPut("/{id:guid}", Update);
        group.MapPost("/{id:guid}/cancel", Cancel);
        group.MapPost("/{id:guid}/bids", PlaceBid);
    }

    static async Task<Ok<List<Auction>>> GetAll(IAuctionService service, AuctionStatus? status) =>
        TypedResults.Ok(await service.GetAllAsync(status));

    static async Task<Results<Ok<Auction>, NotFound>> GetById(Guid id, IAuctionService service)
    {
        var auction = await service.GetByIdAsync(id);
        return auction is null ? TypedResults.NotFound() : TypedResults.Ok(auction);
    }

    static async Task<Results<Created<Auction>, ValidationProblem>> Create(
        CreateAuctionRequest request, IAuctionService service)
    {
        var result = await service.CreateAsync(request);
        return result.IsSuccess
            ? TypedResults.Created($"/auctions/{result.Value!.Id}", result.Value)
            : TypedResults.ValidationProblem(result.Errors!);
    }

    static async Task<Results<Ok<Auction>, NotFound, ValidationProblem, ProblemHttpResult>> Update(
        Guid id, UpdateAuctionRequest request, IAuctionService service) =>
        ToHttp(await service.UpdateAsync(id, request));

    static async Task<Results<Ok<Auction>, NotFound, ValidationProblem, ProblemHttpResult>> Cancel(
        Guid id, IAuctionService service) =>
        ToHttp(await service.CancelAsync(id));
    static async Task<Results<Ok<Auction>, NotFound, ValidationProblem, ProblemHttpResult>> PlaceBid(
        Guid id, PlaceBidRequest request, IAuctionService service) =>
        ToHttp(await service.PlaceBidAsync(id, request));
    
    static Results<Ok<Auction>, NotFound, ValidationProblem, ProblemHttpResult> ToHttp(
        ServiceResult<Auction> result) =>
        result.Error switch
        {
            null => TypedResults.Ok(result.Value!),
            ServiceError.NotFound => TypedResults.NotFound(),
            ServiceError.Validation => TypedResults.ValidationProblem(result.Errors!),
            _ => TypedResults.Problem(result.Message, statusCode: StatusCodes.Status409Conflict)
        };
}