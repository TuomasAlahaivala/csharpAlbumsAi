using System.Net;
using System.Net.Http.Json;
using AlbumsWebApp.Contracts;
using AlbumsWebApp.Models;
using AlbumsWebApp.Services;

namespace AlbumsWebApp.Tests;

public sealed class AppTests
{
    [Fact]
    public async Task Health_endpoints_are_public_and_report_readiness()
    {
        using var factory = new AlbumsWebApplicationFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Production_exceptions_return_problem_details_without_internal_details()
    {
        using var factory = new AlbumsWebApplicationFactory(production: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/test/exception");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Sensitive exception details.", body);
    }

    [Fact]
    public async Task Admin_can_create_view_update_search_and_delete_albums()
    {
        using var factory = new AlbumsWebApplicationFactory();
        using var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = AlbumsWebApplicationFactory.AdminEmail,
            password = AlbumsWebApplicationFactory.AdminPassword
        });
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);

        var create = await client.PostAsJsonAsync("/api/albums", new AlbumRequest
        {
            Title = "Test Album",
            Artist = "Test Artist",
            ReleaseYear = 2024,
            Format = "Vinyl",
            Genre = "Jazz",
            Condition = "Good",
            IsFavorite = true,
            Notes = "Created by the app test."
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var createdAlbum = await create.Content.ReadFromJsonAsync<AlbumResponse>();
        Assert.NotNull(createdAlbum);
        Assert.True(createdAlbum.Id > 0);

        var get = await client.GetAsync($"/api/albums/{createdAlbum.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal("Test Album", (await get.Content.ReadFromJsonAsync<AlbumResponse>())?.Title);

        var search = await client.GetFromJsonAsync<AlbumListResponse>("/api/albums?search=Test%20Artist");
        Assert.NotNull(search);
        Assert.Contains(search.Albums, album => album.Id == createdAlbum.Id);

        var update = await client.PutAsJsonAsync($"/api/albums/{createdAlbum.Id}", new AlbumRequest
        {
            Title = "Updated Album",
            Artist = "Test Artist",
            ReleaseYear = 2024,
            Format = "CD",
            Genre = "Jazz",
            Condition = "Very good",
            IsFavorite = false,
            Notes = string.Empty
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Updated Album", (await update.Content.ReadFromJsonAsync<AlbumResponse>())?.Title);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/albums/{createdAlbum.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/albums/{createdAlbum.Id}")).StatusCode);
    }

    [Fact]
    public async Task Recommendations_use_active_filters_and_include_all_owned_albums_for_exclusion()
    {
        var suggestionService = new RecordingAlbumSuggestionService();
        using var factory = new AlbumsWebApplicationFactory(suggestionService);
        using var client = factory.CreateClient();
        await SignInAsync(client);

        await client.PostAsJsonAsync("/api/albums", AlbumRequest("Kind of Blue", "Jazz"));
        await client.PostAsJsonAsync("/api/albums", AlbumRequest("Rock Record", "Rock"));

        var response = await client.GetAsync("/api/albums/suggestions?search=jazz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(suggestionService.FilteredAlbums);
        Assert.Single(suggestionService.FilteredAlbums);
        Assert.Equal("Kind of Blue", suggestionService.FilteredAlbums[0].Title);
        Assert.NotNull(suggestionService.OwnedAlbums);
        Assert.Equal(2, suggestionService.OwnedAlbums.Count);
    }

    [Fact]
    public async Task Recommendations_do_not_call_groq_when_filter_has_no_albums()
    {
        var suggestionService = new RecordingAlbumSuggestionService();
        using var factory = new AlbumsWebApplicationFactory(suggestionService);
        using var client = factory.CreateClient();
        await SignInAsync(client);

        var response = await client.GetAsync("/api/albums/suggestions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await response.Content.ReadFromJsonAsync<AlbumSuggestionResponse[]>() ?? []);
        Assert.Null(suggestionService.FilteredAlbums);
    }

    private static async Task SignInAsync(HttpClient client)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = AlbumsWebApplicationFactory.AdminEmail,
            password = AlbumsWebApplicationFactory.AdminPassword
        });
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
    }

    private static AlbumRequest AlbumRequest(string title, string genre) => new()
    {
        Title = title,
        Artist = "Test Artist",
        ReleaseYear = 2024,
        Format = "Vinyl",
        Genre = genre,
        Condition = "Good",
        IsFavorite = false,
        Notes = string.Empty
    };

    private sealed class RecordingAlbumSuggestionService : IAlbumSuggestionService
    {
        public IReadOnlyList<Album>? FilteredAlbums { get; private set; }
        public IReadOnlyList<Album>? OwnedAlbums { get; private set; }

        public Task<IReadOnlyList<AlbumSuggestionResponse>> GetSuggestionsAsync(
            IReadOnlyList<Album> filteredAlbums,
            IReadOnlyList<Album> ownedAlbums,
            CancellationToken cancellationToken)
        {
            FilteredAlbums = filteredAlbums;
            OwnedAlbums = ownedAlbums;
            return Task.FromResult<IReadOnlyList<AlbumSuggestionResponse>>([]);
        }
    }
}
