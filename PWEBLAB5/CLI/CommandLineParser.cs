namespace PWEBLAB5.CLI;

public enum CommandType
{
    Help,
    Fetch,
    Search,
    Invalid
}

public class CommandLineOptions
{
    public CommandType Type { get; set; } = CommandType.Invalid;
    public string Argument { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public static class CommandLineParser
{
    public static CommandLineOptions Parse(string[] args)
    {
        var options = new CommandLineOptions();

        if (args.Length == 0)
        {
            options.Type = CommandType.Help;
            return options;
        }

        var command = args[0].ToLower();

        switch (command)
        {
            case "-h":
            case "--help":
                options.Type = CommandType.Help;
                break;

            case "-u":
            case "--url":
                if (args.Length < 2)
                {
                    options.ErrorMessage = "Error: -u option requires a URL argument";
                    return options;
                }
                options.Type = CommandType.Fetch;
                options.Argument = args[1];
                break;

            case "-s":
            case "--search":
                if (args.Length < 2)
                {
                    options.ErrorMessage = "Error: -s option requires a search term";
                    return options;
                }
                // Join all remaining arguments as search term
                options.Type = CommandType.Search;
                options.Argument = string.Join(" ", args.Skip(1));
                break;

            default:
                options.ErrorMessage = $"Error: Unknown option '{command}'";
                break;
        }

        return options;
    }

    public static void ShowHelp()
    {
        Console.WriteLine("go2web - Command Line Web Client");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  go2web -u <URL>         Make an HTTP request to the specified URL");
        Console.WriteLine("  go2web -s <search-term> Search using DuckDuckGo and show top 10 results");
        Console.WriteLine("  go2web -h               Show this help message");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  go2web -u https://example.com");
        Console.WriteLine("  go2web -s climate change");
        Console.WriteLine();
        Console.WriteLine("Features:");
        Console.WriteLine("  - Supports HTTP and HTTPS");
        Console.WriteLine("  - Follows redirects automatically");
        Console.WriteLine("  - Caches responses for faster repeated requests");
        Console.WriteLine("  - Handles both HTML and JSON content");
        Console.WriteLine("  - Interactive search result selection");
    }
}