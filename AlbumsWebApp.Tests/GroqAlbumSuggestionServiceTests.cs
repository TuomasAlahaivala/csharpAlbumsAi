using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AlbumsWebApp.Models;
using AlbumsWebApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace AlbumsWebApp.Tests;

public sealed class GroqAlbumSuggestionServiceTests
{
    [Fact]
    public async Task GetSuggestions_requires_an_api_key()
    {
        using var httpClient = new HttpClient(new TestHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("The handler should not be called.")));
        var service = new GroqAlbumSuggestionService(httpClient, CreateConfiguration());

        var exception = await Assert.ThrowsAsync<GroqRecommendationException>(() =>
            service.GetSuggestionsAsync(
                [Album("Context", "Artist", "Jazz")],
                [Album("Context", "Artist", "Jazz")],
                CancellationToken.None));

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, exception.StatusCode);
    }

    [Fact]
    public async Task GetSuggestions_filters_owned_and_duplicate_albums_and_uses_filtered_context()
    {
        var handler = new TestHttpMessageHandler(async (request, cancellationToken) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("Bearer test-key", request.Headers.Authorization?.ToString());
            Assert.EndsWith("chat/completions", request.RequestUri?.AbsolutePath);
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            Assert.Equal("openai/gpt-oss-20b", body.GetProperty("model").GetString());
            var userContent = body.GetProperty("messages")[1].GetProperty("content").GetString();
            using var context = JsonDocument.Parse(userContent!);
            Assert.Equal(1, context.RootElement.GetProperty("filteredCollection").GetArrayLength());
            Assert.Equal(2, context.RootElement.GetProperty("alreadyOwned").GetArrayLength());

            var modelContent = JsonSerializer.Serialize(new
            {
                recommendations = new[]
                {
                    Recommendation("Kind of Blue", "Miles Davis"),
                    Recommendation("Blue Train", "John Coltrane"),
                    Recommendation("Blue Train", "John Coltrane"),
                    Recommendation("A Love Supreme", "John Coltrane"),
                    Recommendation("Giant Steps", "John Coltrane"),
                    Recommendation("Bitches Brew", "Miles Davis"),
                    Recommendation("Head Hunters", "Herbie Hancock")
                }
            });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    choices = new[] { new { message = new { content = modelContent } } }
                })
            };
        });
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.groq.test/openai/v1/") };
        var service = new GroqAlbumSuggestionService(httpClient, CreateConfiguration(("GROQ_API_KEY", "test-key")));
        var filtered = new[] { Album("Blue", "Joni Mitchell", "Folk") };
        var owned = new[]
        {
            filtered[0],
            Album("Kind of Blue", "Miles Davis", "Jazz")
        };

        var result = await service.GetSuggestionsAsync(filtered, owned, CancellationToken.None);

        Assert.Equal(4, result.Count);
        Assert.Equal(
            ["Blue Train", "A Love Supreme", "Giant Steps", "Bitches Brew"],
            result.Select(item => item.Title));
    }

    [Fact]
    public async Task GetSuggestions_requires_four_valid_recommendations()
    {
        var handler = new TestHttpMessageHandler((_, _) =>
        {
            var content = JsonSerializer.Serialize(new { recommendations = new[] { Recommendation("One", "Artist") } });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    choices = new[] { new { message = new { content } } }
                })
            });
        });
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.groq.test/openai/v1/") };
        var service = new GroqAlbumSuggestionService(httpClient, CreateConfiguration(("GROQ_API_KEY", "test-key")));

        var exception = await Assert.ThrowsAsync<GroqRecommendationException>(() =>
            service.GetSuggestionsAsync(
                [Album("Context", "Artist", "Jazz")],
                [Album("Context", "Artist", "Jazz")],
                CancellationToken.None));

        Assert.Equal(StatusCodes.Status502BadGateway, exception.StatusCode);
    }

    private static object Recommendation(string title, string artist) =>
        new { title, artist, reason = "A strong match for the collection." };

    private static IConfiguration CreateConfiguration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(pair => pair.Key, pair => (string?)pair.Value))
            .Build();

    private static Album Album(string title, string artist, string genre) => new()
    {
        Title = title,
        Artist = artist,
        Genre = genre,
        ReleaseYear = 1970,
        Format = "Vinyl",
        Condition = "Good",
        Notes = "This should not be sent to Groq."
    };

    private sealed class TestHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
