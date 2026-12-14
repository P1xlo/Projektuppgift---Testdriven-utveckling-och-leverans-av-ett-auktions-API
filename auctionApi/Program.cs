using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AuctionRepository>();
builder.Services.AddScoped<BidRepository>();
builder.Services.AddScoped<CategoryRepository>();
// Interfaces så att bud-endpoints kan testas med NSubstitute
builder.Services.AddScoped<IBidRepository, BidRepository>();
builder.Services.AddScoped<IAuctionRepository, AuctionRepository>();
// Status skickas som text ("ongoing") i stället för siffra
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "SimpleAuctions.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddProblemDetails();
var app = builder.Build();
// Behåller rätt statuskod vid felaktiga HTTP-förfrågningar
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException badRequest
    ? badRequest.StatusCode
    : StatusCodes.Status500InternalServerError,
    // Felaktiga anrop från klienten (t.ex. tom body) är väntade 400, de loggas inte som fel.
    // Riktiga serverfel (500) loggas fortfarande.
    SuppressDiagnosticsCallback = context => context.Exception is BadHttpRequestException
});
app.UseSession();
app.MapGet("/", () => Results.Ok(new { message = "Simple Auctions API" }));
app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapUserEndpoints();
app.MapAuthEndpoints();
app.MapAuctionEndpoints();
app.MapBidEndpoints();
app.MapMeEndpoints();
app.MapCategoryEndpoints();
app.Run();

// Gör program tillgänglig för integrationstester
public partial class Program {}
