using PWEBLAB5.CLI;
using PWEBLAB5.Http;
using PWEBLAB5.Parsing;
using PWEBLAB5.Search;

namespace PWEBLAB5;

class Program
{
    private static readonly RawHttpClient httpClient = new();
    private static readonly HttpCache cache = new();

    static async Task<int> Main(string[] args)
    {
        try
        {
            var options = CommandLineParser.Parse(args);

            if (!string.IsNullOrEmpty(options.ErrorMessage))
            {
                Console.WriteLine(options.ErrorMessage);
                Console.WriteLine();
                CommandLineParser.ShowHelp();
                return 1;
            }

            switch (options.Type)
            {
                case CommandType.Help:
                    CommandLineParser.ShowHelp();
                    return 0;

                case CommandType.Fetch:
                    await FetchUrlAsync(options.Argument);
                    return 0;

                case CommandType.Search:
                    await SearchAsync(options.Argument);
                    return 0;

                default:
                    CommandLineParser.ShowHelp();
                    return 1;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task FetchUrlAsync(string url)
    {
        // Normalize URL
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url;
        }

        Console.WriteLine($"Fetching: {url}");

        // Check cache first
        var cached = cache.Get(url);
        if (cached != null)
        {
            Console.WriteLine("[Retrieved from cache]");
            DisplayResponse(cached.Response);
            return;
        }

        // Fetch from network
        var response = await httpClient.SendRequestAsync(url);

        // Cache the response
        cache.Set(url, response);

        DisplayResponse(response);
    }

    private static void DisplayResponse(HttpResponse response)
    {
        Console.WriteLine($"Status: {response.StatusCode} {response.StatusMessage}");
        Console.WriteLine();

        // Process content based on content type
        var output = ContentNegotiator.ProcessResponse(response);

        // Limit output for very long responses
        if (output.Length > 10000)
        {
            Console.WriteLine(output[..10000]);
            Console.WriteLine();
            Console.WriteLine($"... (truncated, {output.Length - 10000} more characters)");
        }
        else
        {
            Console.WriteLine(output);
        }
    }

    private static async Task SearchAsync(string query)
    {
        Console.WriteLine($"Searching for: {query}");
        Console.WriteLine();

        var search = new DuckDuckGoSearch(httpClient);
        var results = await search.SearchAsync(query, 10);

        if (results.Count == 0)
        {
            Console.WriteLine("No results found.");
            return;
        }

        Console.WriteLine($"Found {results.Count} result{(results.Count != 1 ? "s" : "")}:");
        Console.WriteLine();

        foreach (var result in results)
        {
            Console.WriteLine(result.ToString());
        }

        // Interactive result selection
        Console.WriteLine($"Enter a number (1-{results.Count}) to open a result, or press Enter to exit:");
        var input = Console.ReadLine();

        if (int.TryParse(input, out int selection) && selection >= 1 && selection <= results.Count)
        {
            var selectedResult = results[selection - 1];
            Console.WriteLine();
            Console.WriteLine($"Opening: {selectedResult.Title}");
            Console.WriteLine();

            await FetchUrlAsync(selectedResult.Url);
        }
    }
}