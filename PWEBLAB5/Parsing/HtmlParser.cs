using HtmlAgilityPack;
using System.Text;
using System.Web;

namespace PWEBLAB5.Parsing;

public static class HtmlParser
{
    public static string ConvertToText(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // Remove script and style elements
        doc.DocumentNode.Descendants()
            .Where(n => n.Name == "script" || n.Name == "style")
            .ToList()
            .ForEach(n => n.Remove());

        // Extract text
        var text = new StringBuilder();
        ExtractText(doc.DocumentNode, text);

        // Clean up whitespace
        var result = text.ToString();
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\n{3,}", "\n\n");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"[ \t]+", " ");
        result = result.Trim();

        return result;
    }

    private static void ExtractText(HtmlNode node, StringBuilder text)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child.NodeType == HtmlNodeType.Text)
            {
                var decoded = HttpUtility.HtmlDecode(child.InnerText);
                text.Append(decoded);
            }
            else if (child.NodeType == HtmlNodeType.Element)
            {
                // Add line breaks for block elements
                if (IsBlockElement(child.Name))
                {
                    text.Append("\n");
                }

                ExtractText(child, text);

                if (IsBlockElement(child.Name))
                {
                    text.Append("\n");
                }
            }
        }
    }

    private static bool IsBlockElement(string tagName)
    {
        var blockElements = new[]
        {
            "p", "div", "h1", "h2", "h3", "h4", "h5", "h6",
            "br", "hr", "ul", "ol", "li", "table", "tr", "td", "th",
            "header", "footer", "section", "article", "nav", "aside"
        };

        return blockElements.Contains(tagName.ToLower());
    }
}