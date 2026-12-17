using AlbumsWebApp.Contracts;
using AlbumsWebApp.Models;

namespace AlbumsWebApp.Services;

public interface IAlbumSuggestionService
{
    Task<IReadOnlyList<AlbumSuggestionResponse>> GetSuggestionsAsync(
        IReadOnlyList<Album> filteredAlbums,
        IReadOnlyList<Album> ownedAlbums,
        CancellationToken cancellationToken);
}
