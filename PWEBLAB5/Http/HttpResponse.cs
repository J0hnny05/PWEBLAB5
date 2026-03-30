namespace PWEBLAB5.Http;

public class HttpResponse
{
    public int StatusCode { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public Dictionary<string, string> Headers { get; set; } = new();
    public string Body { get; set; } = string.Empty;
    public string HttpVersion { get; set; } = "HTTP/1.1";

    public bool IsRedirect => StatusCode is 301 or 302 or 307 or 308;

    public string? GetHeader(string name)
    {
        return Headers.FirstOrDefault(h =>
            h.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
    }

    public string? ContentType => GetHeader("Content-Type");
    public string? Location => GetHeader("Location");
    public string? CacheControl => GetHeader("Cache-Control");
    public string? Expires => GetHeader("Expires");
    public string? ETag => GetHeader("ETag");
    public string? LastModified => GetHeader("Last-Modified");
}