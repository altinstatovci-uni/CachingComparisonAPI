// =============================================================================
// CachingComparisonAPI — Application Entry Point
//
// Research purpose:
//   This API is used to benchmark SERVER-SIDE caching (Redis) against
//   CLIENT-SIDE caching (HTTP Cache-Control / ETag headers) in a
//   .NET Web API context.
//
//   Server-side caching:  The server stores responses in Redis. Clients always
//                         send a full request; the server short-circuits the DB
//                         call when a valid cache entry exists.
//
//   Client-side caching:  The browser / HTTP client stores the response locally
//                         and can skip the network round-trip entirely using
//                         Cache-Control max-age or conditional requests (ETags).
// =============================================================================

using CachingComparisonAPI.Caching;
using CachingComparisonAPI.Configurations;
using CachingComparisonAPI.Data;
using CachingComparisonAPI.Repositories;
using CachingComparisonAPI.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Database ──────────────────────────────────────────────────────────────────
// SQLite is used for portability (zero-install).
// To switch to SQL Server, replace UseSqlite with UseSqlServer and update the
// connection string in appsettings.json.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=products.db"));

// ── Redis Distributed Cache ───────────────────────────────────────────────────
// StackExchange.Redis is registered behind the IDistributedCache abstraction.
// The InstanceName prefix namespaces all keys in Redis, preventing collisions
// when multiple application environments share the same Redis instance.
var redisConfig = builder.Configuration.GetSection("Redis").Get<RedisConfiguration>()
    ?? new RedisConfiguration();

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConfig.ConnectionString;
    options.InstanceName = "CachingComparisonAPI:";
});

// ── Application Services (DI registrations) ───────────────────────────────────
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

// ICacheService is Singleton because IDistributedCache (Redis) is itself thread-safe
// and long-lived; creating a new RedisCacheService per request is unnecessary.
builder.Services.AddSingleton<ICacheService, RedisCacheService>();

// ── MVC Controllers ───────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
// Swashbuckle reads XML documentation comments (<summary> tags) from the
// compiled assembly to produce rich API descriptions in the Swagger UI.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "CachingComparisonAPI",
        Version = "v1",
        Description =
            "Research API for benchmarking server-side Redis caching vs. " +
            "client-side HTTP caching in ASP.NET Core. " +
            "The database is pre-seeded with 10,000 products on first startup."
    });

    // Include XML comments so endpoint summaries appear in the Swagger UI.
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

// ── Logging ───────────────────────────────────────────────────────────────────
// Console logging lets researchers see cache-hit / cache-miss / DB-query events
// in real time while running benchmark tools (e.g. k6, Apache Bench, Postman).
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// ── Database Initialisation & Seeding ─────────────────────────────────────────
// On every startup: ensures the SQLite file + schema exist, then seeds 10,000
// fake products if the table is empty. Seeding is idempotent — safe to restart.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var seederLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await ProductSeeder.SeedAsync(dbContext, seederLogger);
}

// ── HTTP Middleware Pipeline ───────────────────────────────────────────────────
// Swagger UI is available in all environments for convenience during research.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "CachingComparisonAPI v1");
    // Serve the Swagger UI at the application root (http://localhost:5193/).
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "CachingComparisonAPI — Swagger UI";
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();