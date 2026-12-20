using System.Threading.RateLimiting;
using GovenSiteAPI.Models;
using GovenSiteAPI.Persistence;
using GovenSiteAPI.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var message = context.ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault();

        return new BadRequestObjectResult(new
        {
            error = message ?? "Invalid request"
        });
    };
});

builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<WeatherService>();
builder.Services.AddHttpClient<SpotifyService>();

builder.Services.AddSingleton<DataCache>();
builder.Services.AddHostedService<RefreshService>();

builder.Services.AddSingleton<GuestbookCommentStore>();

builder.Services.Configure<WeatherConfiguration>(
    builder.Configuration.GetSection("WeatherConfiguration"));
builder.Services.Configure<SpotifyConfiguration>(
    builder.Configuration.GetSection("SpotifyConfiguration"));

var permitLimit = builder.Configuration.GetValue<int>("RateLimiting:PermitLimit");
if (permitLimit <= 0)
{
    throw new InvalidOperationException("RateLimiting:PermitLimit must be greater than zero.");
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? throw new InvalidOperationException("Cors:AllowedOrigins is not configured.");

builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

var guestbookStore = app.Services.GetRequiredService<GuestbookCommentStore>();
await guestbookStore.InitializeAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthorization();
app.UseCors("Frontend");
app.MapControllers();

app.Run();