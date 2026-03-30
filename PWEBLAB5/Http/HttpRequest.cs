namespace PWEBLAB5.Http;

public class HttpRequest
{
    public string Method { get; set; } = "GET";
    public string Url { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 80;
    public string Path { get; set; } = "/";
    public Dictionary<string, string> Headers { get; set; } = new();
    public bool IsHttps { get; set; }

    public static HttpRequest FromUrl(string url)
    {
        var request = new HttpRequest();

        // Parse URL
        if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            request.IsHttps = true;
            request.Port = 443;
            url = url[8..]; // Remove "https://"
        }
        else if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            request.IsHttps = false;
            request.Port = 80;
            url = url[7..]; // Remove "http://"
        }
        else
        {
            // Default to HTTPS if no protocol specified
            request.IsHttps = true;
            request.Port = 443;
        }

        // Extract host and path
        int slashIndex = url.IndexOf('/');
        if (slashIndex >= 0)
        {
            request.Host = url[..slashIndex];
            request.Path = url[slashIndex..];
        }
        else
        {
            request.Host = url;
            request.Path = "/";
        }

        // Handle port in host
        int colonIndex = request.Host.IndexOf(':');
        if (colonIndex >= 0)
        {
            request.Port = int.Parse(request.Host[(colonIndex + 1)..]);
            request.Host = request.Host[..colonIndex];
        }

        request.Url = url;

        // Set default headers
        request.Headers["Host"] = request.Host;
        request.Headers["User-Agent"] = "go2web/1.0";
        request.Headers["Accept"] = "*/*";
        request.Headers["Connection"] = "close";

        return request;
    }

    public string ToHttpString()
    {
        var builder = new System.Text.StringBuilder();
        builder.AppendLine($"{Method} {Path} HTTP/1.1");

        foreach (var header in Headers)
        {
            builder.AppendLine($"{header.Key}: {header.Value}");
        }

        builder.AppendLine();
        return builder.ToString();
    }
}