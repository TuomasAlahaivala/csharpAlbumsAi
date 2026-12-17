namespace AlbumsWebApp.Services;

public sealed class GroqRecommendationException(int statusCode, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
