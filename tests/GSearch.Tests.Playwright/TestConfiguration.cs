namespace GSearch.Tests.Playwright;

/// <summary>
/// Configuration settings for Playwright tests
/// </summary>
public static class TestConfiguration
{
    /// <summary>
    /// Base URL for the Search API service
    /// </summary>
    public const string SearchApiBaseUrl = "http://localhost:5000";

    /// <summary>
    /// Base URL for the Crawler API service
    /// </summary>
    public const string CrawlerApiBaseUrl = "http://localhost:5142";

    /// <summary>
    /// Default timeout for API requests (in milliseconds)
    /// </summary>
    public const int DefaultTimeout = 30000;

    /// <summary>
    /// Timeout for long-running operations like crawl jobs (in milliseconds)
    /// </summary>
    public const int LongRunningTimeout = 60000;

    /// <summary>
    /// Default page size for pagination tests
    /// </summary>
    public const int DefaultPageSize = 10;

    /// <summary>
    /// Maximum page size allowed by the API
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// Default delay between crawl requests (in milliseconds)
    /// </summary>
    public const int DefaultCrawlDelay = 1000;

    /// <summary>
    /// Test domains for domain filtering tests
    /// </summary>
    public static readonly string[] TestDomains = new[]
    {
        "docs.microsoft.com",
        "learn.microsoft.com",
        "github.com",
        "stackoverflow.com"
    };

    /// <summary>
    /// Sample search queries for testing
    /// </summary>
    public static readonly string[] SampleQueries = new[]
    {
        "dotnet",
        "csharp",
        "api",
        "documentation",
        "programming"
    };

    /// <summary>
    /// Valid URLs for crawler testing
    /// </summary>
    public static readonly string[] TestUrls = new[]
    {
        "https://example.com",
        "https://www.iana.org/domains/reserved"
    };

    /// <summary>
    /// Invalid URLs for negative testing
    /// </summary>
    public static readonly string[] InvalidUrls = new[]
    {
        "not-a-url",
        "ftp://invalid-protocol.com",
        "",
        "http://",
        "https://"
    };
}
