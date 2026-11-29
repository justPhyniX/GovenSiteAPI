using System.Threading.RateLimiting;
using GovenSiteAPI.Models;
using GovenSiteAPI.Persistence;
using GovenSiteAPI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<WeatherService>();
builder.Services.AddHttpClient<SpotifyService>();

builder.Services.AddSingleton<DataCache>();
builder.Services.AddHostedService<RefreshService>();

builder.Services.Configure<WeatherConfiguration>(
    builder.Configuration.GetSection("WeatherConfiguration"));
builder.Services.Configure<SpotifyConfiguration>(
    builder.Configuration.GetSection("SpotifyConfiguration"));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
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