namespace PWEBLAB5.Http;

public class CachedResponse
{
    public string Url { get; set; } = string.Empty;
    public HttpResponse Response { get; set; } = new();
    public DateTime CachedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? ETag { get; set; }
    public string? LastModified { get; set; }

    public bool IsExpired()
    {
        return DateTime.Now > ExpiresAt;
    }
}