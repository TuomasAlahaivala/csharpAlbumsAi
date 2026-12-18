using AlbumsWebApp.Data;
using AlbumsWebApp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using System.Threading.RateLimiting;

var initializeAdmin = args.Contains("--initialize-admin", StringComparer.Ordinal);
var migrateDatabase = args.Contains("--migrate-database", StringComparer.Ordinal);
var builderArgs = args
    .Where(argument => argument is not "--initialize-admin" and not "--migrate-database")
    .ToArray();
var builder = WebApplication.CreateBuilder(builderArgs);
DotEnv.Load(builder.Environment.ContentRootPath);
builder.Configuration.AddEnvironmentVariables();

if (!builder.Environment.IsDevelopment()
    && builder.Configuration["ForwardedHeaders:TrustedNetwork"] is { } trustedNetwork)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(trustedNetwork));
    });
}

if (initializeAdmin)
{
    AdminCredentialInitializer.Initialize(builder.Environment.ContentRootPath);
    return;
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AlbumsDbContext>((services, options) =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("AlbumsDb")
        ?? throw new InvalidOperationException("Connection string 'AlbumsDb' is not configured.");
    options.UseNpgsql(connectionString);
});
builder.Services.AddScoped<AlbumStore>();
builder.Services.AddHttpClient<IAlbumSuggestionService, GroqAlbumSuggestionService>(client =>
{
    client.BaseAddress = new Uri("https://api.groq.com/openai/v1/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var adminEmail = configuration["ADMIN_EMAIL"]
        ?? throw new InvalidOperationException("ADMIN_EMAIL is not configured. Run the application with --initialize-admin.");
    var adminPasswordHash = configuration["ADMIN_PASSWORD_HASH"]
        ?? throw new InvalidOperationException("ADMIN_PASSWORD_HASH is not configured. Run the application with --initialize-admin.");
    return new AdminAuthenticationService(adminEmail, adminPasswordHash);
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "AlbumAuth";
        options.Cookie.HttpOnly = true;
        options.Cookie.Path = "/";
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("admin-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

if (migrateDatabase)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AlbumsDbContext>();
    if (!dbContext.Database.IsRelational())
        throw new InvalidOperationException("Database migrations require a relational database provider.");

    await dbContext.Database.MigrateAsync();
    Console.WriteLine("Database migrations completed.");
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.MapGet("/health/live", () => Results.Ok(new { status = "live" })).AllowAnonymous();
app.MapGet("/health/ready", async (AlbumsDbContext dbContext, CancellationToken cancellationToken) =>
    !dbContext.Database.IsRelational() || await dbContext.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "ready" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable)).AllowAnonymous();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.Map("/api/{**path}", () => Results.Problem(
    statusCode: StatusCodes.Status404NotFound,
    title: "API endpoint not found.")).RequireAuthorization();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
