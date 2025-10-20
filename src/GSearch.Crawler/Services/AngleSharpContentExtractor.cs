using AngleSharp;
using AngleSharp.Html.Parser;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;

namespace GSearch.Crawler.Services;

/// <summary>
/// Content extractor using AngleSharp HTML parser
/// </summary>
public class AngleSharpContentExtractor : IContentExtractor
{
    private readonly IHtmlParser _parser;

    public AngleSharpContentExtractor()
    {
        var config = Configuration.Default;
        var context = BrowsingContext.New(config);
        _parser = context.GetService<IHtmlParser>()!;
    }

    public CrawlResult ExtractContent(string url, string htmlContent)
    {
        var result = new CrawlResult
        {
            Url = url,
            HtmlContent = htmlContent,
            Success = true,
            ContentSize = htmlContent.Length
        };

        try
        {
            var document = _parser.ParseDocument(htmlContent);

            // Extract title
            result.Title = document.Title ?? string.Empty;

            // Extract meta description
            var metaDescription = document.QuerySelector("meta[name='description']");
            result.Description = metaDescription?.GetAttribute("content") ?? string.Empty;

            // Extract meta keywords
            var metaKeywords = document.QuerySelector("meta[name='keywords']");
            if (metaKeywords != null)
            {
                var keywords = metaKeywords.GetAttribute("content") ?? string.Empty;
                result.Keywords = keywords
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(k => k.Trim())
                    .Where(k => !string.IsNullOrWhiteSpace(k))
                    .ToList();
            }

            // Extract language
            var htmlTag = document.QuerySelector("html");
            result.Language = htmlTag?.GetAttribute("lang") ?? "en";

            // Extract text content (remove scripts, styles, etc.)
            var scripts = document.QuerySelectorAll("script, style, nav, footer, header");
            foreach (var script in scripts)
            {
                script.Remove();
            }

            var body = document.Body;
            result.TextContent = body?.TextContent?.Trim() ?? string.Empty;

            // Clean up excessive whitespace
            result.TextContent = System.Text.RegularExpressions.Regex.Replace(
                result.TextContent,
                @"\s+",
                " "
            ).Trim();

            // Extract links
            var links = document.QuerySelectorAll("a[href]");
            result.LinksFound = links
                .Select(link => link.GetAttribute("href"))
                .Where(href => !string.IsNullOrWhiteSpace(href))
                .Select(href => NormalizeUrl(url, href!))
                .Where(href => href != null)
                .Cast<string>()
                .Distinct()
                .ToList();

            // Extract images
            var images = document.QuerySelectorAll("img[src]");
            result.ImagesFound = images
                .Select(img => img.GetAttribute("src"))
                .Where(src => !string.IsNullOrWhiteSpace(src))
                .Select(src => NormalizeUrl(url, src!))
                .Where(src => src != null)
                .Cast<string>()
                .Distinct()
                .ToList();

            // If no description, use first paragraph
            if (string.IsNullOrWhiteSpace(result.Description))
            {
                var firstParagraph = document.QuerySelector("p");
                if (firstParagraph != null)
                {
                    var text = firstParagraph.TextContent?.Trim() ?? string.Empty;
                    result.Description = text.Length > 160
                        ? text.Substring(0, 160) + "..."
                        : text;
                }
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    private string? NormalizeUrl(string baseUrl, string url)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            // Skip anchors, mailto, tel, javascript, etc.
            if (url.StartsWith("#") ||
                url.StartsWith("mailto:") ||
                url.StartsWith("tel:") ||
                url.StartsWith("javascript:"))
            {
                return null;
            }

            // Handle absolute URLs
            if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUri))
            {
                return absoluteUri.ToString();
            }

            // Handle relative URLs
            if (Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            {
                if (Uri.TryCreate(baseUri, url, out var resolvedUri))
                {
                    return resolvedUri.ToString();
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
