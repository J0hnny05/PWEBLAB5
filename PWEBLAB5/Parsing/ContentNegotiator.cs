using System.Text.Json;
using PWEBLAB5.Http;

namespace PWEBLAB5.Parsing;

public static class ContentNegotiator
{
    public static string ProcessResponse(HttpResponse response)
    {
        var contentType = response.ContentType?.ToLower() ?? "";

        // Handle JSON content
        if (contentType.Contains("application/json") || contentType.Contains("text/json"))
        {
            return FormatJson(response.Body);
        }

        // Handle HTML content
        if (contentType.Contains("text/html") || contentType.Contains("application/xhtml"))
        {
            return HtmlParser.ConvertToText(response.Body);
        }

        // Handle plain text
        if (contentType.Contains("text/plain"))
        {
            return response.Body;
        }

        // Default: try to detect content type by analyzing the body
        var trimmedBody = response.Body.TrimStart();

        if (trimmedBody.StartsWith("{") || trimmedBody.StartsWith("["))
        {
            // Looks like JSON
            return FormatJson(response.Body);
        }

        if (trimmedBody.StartsWith("<"))
        {
            // Looks like HTML/XML
            return HtmlParser.ConvertToText(response.Body);
        }

        // Return as-is for other content types
        return response.Body;
    }

    private static string FormatJson(string json)
    {
        try
        {
            // Pretty-print JSON
            using var doc = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
        catch
        {
            // If parsing fails, return as-is
            return json;
        }
    }
}