using System.Text.Json.Serialization;
using BidHub.Auctions.Data;
using BidHub.Auctions.Endpoints;
using BidHub.Auctions.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<AuctionsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Auctions")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IAuctionRepository, AuctionRepository>();
builder.Services.AddScoped<IAuctionService, AuctionService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "BidHub Auctions v1"));
}

app.MapAuctionEndpoints();

app.Run();