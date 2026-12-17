using System.Text.Json;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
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
// AV-09: Render ligger bakom en proxy. Klientens riktiga IP kommer i X-Forwarded-For.
// ForwardLimit är 1 som standard, så bara den sista adressen (som proxyn lade till) används.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
// AV-09: högst ett visst antal inloggningsförsök per minut och IP-adress, därefter 429
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Too many login attempts. Try again in a minute." }, token);
    options.AddPolicy("login", context =>
    {
        int permitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
            .GetValue("RateLimiting:LoginPermitLimit", 5);
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});
var app = builder.Build();
app.UseForwardedHeaders();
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
app.UseRateLimiter();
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
