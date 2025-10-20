namespace GSearch.Core.Models;

/// <summary>
/// Represents the result of crawling a URL
/// </summary>
public class CrawlResult
{
    /// <summary>
    /// The URL that was crawled
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// HTTP status code received
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>
    /// Content type (e.g., "text/html")
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Whether the crawl was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// HTML content of the page
    /// </summary>
    public string HtmlContent { get; set; } = string.Empty;

    /// <summary>
    /// Extracted text content (without HTML tags)
    /// </summary>
    public string TextContent { get; set; } = string.Empty;

    /// <summary>
    /// Page title
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Meta description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Meta keywords
    /// </summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>
    /// URLs found on this page
    /// </summary>
    public List<string> LinksFound { get; set; } = new();

    /// <summary>
    /// Image URLs found on this page
    /// </summary>
    public List<string> ImagesFound { get; set; } = new();

    /// <summary>
    /// Language of the content
    /// </summary>
    public string Language { get; set; } = "en";

    /// <summary>
    /// When the page was crawled
    /// </summary>
    public DateTime CrawledAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Time taken to crawl (milliseconds)
    /// </summary>
    public long DurationMs { get; set; }

    /// <summary>
    /// Error message if crawl failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Content size in bytes
    /// </summary>
    public long ContentSize { get; set; }
}
