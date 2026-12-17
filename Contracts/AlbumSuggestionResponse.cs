namespace AlbumsWebApp.Contracts;

/// <summary>Represents an album recommended for the collection.</summary>
public sealed record AlbumSuggestionResponse(string Title, string Artist, string Reason);
