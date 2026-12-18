using AlbumsWebApp.Data;
using AlbumsWebApp.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using AlbumsWebApp.Contracts;
using AlbumsWebApp.Models;

namespace AlbumsWebApp.Tests;

internal sealed class AlbumsWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@example.com";
    public const string AdminPassword = "correct-horse-battery-staple";
    private readonly IAlbumSuggestionService _albumSuggestionService;
    private readonly bool _production;

    public AlbumsWebApplicationFactory(IAlbumSuggestionService? albumSuggestionService = null, bool production = false)
    {
        _albumSuggestionService = albumSuggestionService ?? new TestAlbumSuggestionService();
        _production = production;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (_production)
            builder.UseEnvironment(Environments.Production);

        var passwordHash = new PasswordHasher<string>().HashPassword(AdminEmail, AdminPassword);
        var databaseName = $"albums-tests-{Guid.NewGuid()}";
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AlbumsDb"] = "Host=localhost;Database=albums-test",
                ["ADMIN_EMAIL"] = AdminEmail,
                ["ADMIN_PASSWORD_HASH"] = passwordHash
            }));

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ExceptionTestController).Assembly);
            services.RemoveAll<AlbumsDbContext>();
            services.RemoveAll<DbContextOptions<AlbumsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AlbumsDbContext>>();
            services.AddDbContext<AlbumsDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
            services.RemoveAll<AdminAuthenticationService>();
            services.AddSingleton(new AdminAuthenticationService(AdminEmail, passwordHash));
            services.RemoveAll<IAlbumSuggestionService>();
            services.AddSingleton(_albumSuggestionService);
        });
    }

    private sealed class TestAlbumSuggestionService : IAlbumSuggestionService
    {
        public Task<IReadOnlyList<AlbumSuggestionResponse>> GetSuggestionsAsync(
            IReadOnlyList<Album> filteredAlbums,
            IReadOnlyList<Album> ownedAlbums,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AlbumSuggestionResponse>>([]);
    }
}
