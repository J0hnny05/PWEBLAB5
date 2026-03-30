namespace PWEBLAB5.Search;

public class SearchResult
{
    public int Index { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;

    public override string ToString()
    {
        return $"[{Index}] {Title}\n    {Url}\n    {Snippet}\n";
    }
}