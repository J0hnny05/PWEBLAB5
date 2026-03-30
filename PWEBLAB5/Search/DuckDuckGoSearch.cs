using HtmlAgilityPack;
using PWEBLAB5.Http;
using System.Web;

namespace PWEBLAB5.Search;

public class DuckDuckGoSearch
{
    private readonly RawHttpClient _httpClient;

    public DuckDuckGoSearch(RawHttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<SearchResult>> SearchAsync(string query, int maxResults = 10)
    {
        // Use DuckDuckGo HTML search
        var encodedQuery = HttpUtility.UrlEncode(query);
        var searchUrl = $"https://html.duckduckgo.com/html/?q={encodedQuery}";

        var response = await _httpClient.SendRequestAsync(searchUrl);

        if (response.StatusCode != 200)
        {
            throw new Exception($"Search failed with status code: {response.StatusCode}");
        }

        return ParseSearchResults(response.Body, maxResults);
    }

    private List<SearchResult> ParseSearchResults(string html, int maxResults)
    {
        var results = new List<SearchResult>();
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // DuckDuckGo HTML uses div with class "result" - get all of them
        var resultDivs = doc.DocumentNode.SelectNodes("//div[contains(@class, 'result')]");

        if (resultDivs == null || !resultDivs.Any())
        {
            return results;
        }

        int index = 1;
        var seenUrls = new HashSet<string>(); // Avoid duplicates

        foreach (var resultDiv in resultDivs)
        {
            if (results.Count >= maxResults)
                break;

            try
            {
                // Find the title link
                var titleLink = resultDiv.SelectSingleNode(".//a[@class='result__a']");
                if (titleLink == null)
                    continue;

                var title = HttpUtility.HtmlDecode(titleLink.InnerText.Trim());
                if (string.IsNullOrWhiteSpace(title))
                    continue;

                var url = titleLink.GetAttributeValue("href", "");

                // Extract the actual URL from DuckDuckGo redirect
                if (url.StartsWith("//duckduckgo.com/l/?") || url.StartsWith("/l/?"))
                {
                    var uddgMatch = System.Text.RegularExpressions.Regex.Match(url, @"uddg=([^&]+)");
                    if (uddgMatch.Success)
                    {
                        url = HttpUtility.UrlDecode(uddgMatch.Groups[1].Value);
                    }
                }

                // Skip if URL is invalid or duplicate
                if (string.IsNullOrWhiteSpace(url) || seenUrls.Contains(url))
                    continue;

                seenUrls.Add(url);

                // Extract snippet
                var snippetNode = resultDiv.SelectSingleNode(".//a[@class='result__snippet']");
                var snippet = snippetNode != null
                    ? HttpUtility.HtmlDecode(snippetNode.InnerText.Trim())
                    : "";

                // Clean up snippet
                if (snippet.Length > 250)
                {
                    snippet = snippet.Substring(0, 247) + "...";
                }

                results.Add(new SearchResult
                {
                    Index = index++,
                    Title = title,
                    Url = url,
                    Snippet = snippet
                });
            }
            catch
            {
                // Skip malformed results
                continue;
            }
        }

        return results;
    }
}