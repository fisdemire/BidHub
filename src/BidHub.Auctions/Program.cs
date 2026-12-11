using Microsoft.EntityFrameworkCore;
using BidHub.Auctions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AuctionsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Auctions")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();