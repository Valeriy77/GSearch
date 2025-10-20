using System.Text.Json;
using Microsoft.Playwright;

namespace GSearch.Tests.Playwright;

/// <summary>
/// Helper methods for Playwright tests
/// </summary>
public static class TestHelpers
{
    /// <summary>
    /// Waits for a crawl job to reach a terminal state (Completed, Failed, or Stopped)
    /// </summary>
    public static async Task<JsonElement?> WaitForCrawlJobCompletion(
        IAPIRequestContext apiContext,
        string jobId,
        int timeoutMs = 30000,
        int pollIntervalMs = 1000)
    {
        var startTime = DateTime.UtcNow;
        var timeout = TimeSpan.FromMilliseconds(timeoutMs);

        while (DateTime.UtcNow - startTime < timeout)
        {
            var response = await apiContext.GetAsync($"/api/crawler/jobs/{jobId}");

            if (response.Ok)
            {
                var body = await response.JsonAsync();
                var status = body?.GetProperty("status").GetString();

                if (status == "Completed" || status == "Failed" || status == "Stopped")
                {
                    return body;
                }
            }

            await Task.Delay(pollIntervalMs);
        }

        throw new TimeoutException($"Crawl job {jobId} did not complete within {timeoutMs}ms");
    }

    /// <summary>
    /// Validates that a search result has all required fields
    /// </summary>
    public static void ValidateSearchResult(JsonElement result)
    {
        if (!result.TryGetProperty("id", out _))
            throw new AssertionException("Search result missing 'id' field");

        if (!result.TryGetProperty("title", out _))
            throw new AssertionException("Search result missing 'title' field");

        if (!result.TryGetProperty("url", out _))
            throw new AssertionException("Search result missing 'url' field");

        if (!result.TryGetProperty("snippet", out _))
            throw new AssertionException("Search result missing 'snippet' field");

        if (!result.TryGetProperty("domain", out _))
            throw new AssertionException("Search result missing 'domain' field");

        if (!result.TryGetProperty("relevanceScore", out var scoreElement))
            throw new AssertionException("Search result missing 'relevanceScore' field");

        var score = scoreElement.GetDouble();
        if (score < 0 || score > 1)
            throw new AssertionException($"Invalid relevance score: {score} (must be between 0 and 1)");

        if (!result.TryGetProperty("lastIndexed", out _))
            throw new AssertionException("Search result missing 'lastIndexed' field");
    }

    /// <summary>
    /// Validates that a crawl job has all required fields
    /// </summary>
    public static void ValidateCrawlJob(JsonElement job)
    {
        if (!job.TryGetProperty("id", out _))
            throw new AssertionException("Crawl job missing 'id' field");

        if (!job.TryGetProperty("name", out _))
            throw new AssertionException("Crawl job missing 'name' field");

        if (!job.TryGetProperty("status", out _))
            throw new AssertionException("Crawl job missing 'status' field");

        if (!job.TryGetProperty("seedUrls", out _))
            throw new AssertionException("Crawl job missing 'seedUrls' field");

        if (!job.TryGetProperty("pagesCrawled", out _))
            throw new AssertionException("Crawl job missing 'pagesCrawled' field");

        if (!job.TryGetProperty("pagesIndexed", out _))
            throw new AssertionException("Crawl job missing 'pagesIndexed' field");

        if (!job.TryGetProperty("errorCount", out _))
            throw new AssertionException("Crawl job missing 'errorCount' field");
    }

    /// <summary>
    /// Creates a test crawl job with default values
    /// </summary>
    public static object CreateTestCrawlJob(
        string name = "Test Crawl Job",
        string[]? seedUrls = null,
        string[]? allowedDomains = null,
        int maxDepth = 2,
        int maxPages = 10,
        int crawlDelay = 1000,
        bool respectRobotsTxt = true)
    {
        return new
        {
            name,
            seedUrls = seedUrls ?? new[] { "https://example.com" },
            allowedDomains = allowedDomains ?? new[] { "example.com" },
            maxDepth,
            maxPages,
            crawlDelay,
            respectRobotsTxt
        };
    }

    /// <summary>
    /// Creates a test search request with default values
    /// </summary>
    public static object CreateTestSearchRequest(
        string query = "dotnet",
        int page = 1,
        int pageSize = 10,
        string[]? allowedDomains = null)
    {
        return new
        {
            query,
            page,
            pageSize,
            allowedDomains
        };
    }

    /// <summary>
    /// Extracts all results from a paginated search response
    /// </summary>
    public static async Task<List<JsonElement>> GetAllSearchResults(
        IAPIRequestContext apiContext,
        string query,
        int pageSize = 10,
        string[]? domains = null)
    {
        var allResults = new List<JsonElement>();
        var currentPage = 1;
        var hasNextPage = true;

        while (hasNextPage)
        {
            var domainParam = domains != null ? $"&domains={string.Join(",", domains)}" : "";
            var response = await apiContext.GetAsync(
                $"/api/search?query={query}&page={currentPage}&pageSize={pageSize}{domainParam}");

            if (!response.Ok)
                break;

            var body = await response.JsonAsync();
            var results = body?.GetProperty("results");

            if (results?.GetArrayLength() > 0)
            {
                allResults.AddRange(results.Value.EnumerateArray());
            }

            hasNextPage = body?.GetProperty("hasNextPage").GetBoolean() ?? false;
            currentPage++;

            // Safety limit to prevent infinite loops
            if (currentPage > 100)
                break;
        }

        return allResults;
    }

    /// <summary>
    /// Waits until the API is responsive
    /// </summary>
    public static async Task<bool> WaitForApiReady(
        IAPIRequestContext apiContext,
        string healthEndpoint,
        int timeoutMs = 30000,
        int pollIntervalMs = 1000)
    {
        var startTime = DateTime.UtcNow;
        var timeout = TimeSpan.FromMilliseconds(timeoutMs);

        while (DateTime.UtcNow - startTime < timeout)
        {
            try
            {
                var response = await apiContext.GetAsync(healthEndpoint);

                if (response.Ok)
                {
                    var body = await response.JsonAsync();
                    var status = body?.GetProperty("status").GetString();

                    if (status == "healthy")
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // API not ready yet, continue waiting
            }

            await Task.Delay(pollIntervalMs);
        }

        return false;
    }

    /// <summary>
    /// Verifies that Prometheus metrics contain expected patterns
    /// </summary>
    public static void ValidatePrometheusMetrics(string metricsText)
    {
        if (!metricsText.Contains("# HELP"))
            throw new AssertionException("Prometheus metrics missing HELP comments");

        if (!metricsText.Contains("# TYPE"))
            throw new AssertionException("Prometheus metrics missing TYPE comments");

        // Should have HTTP metrics
        if (!metricsText.Contains("http_"))
            throw new AssertionException("Prometheus metrics missing HTTP metrics");
    }

    /// <summary>
    /// Creates a simple assertion exception for validation failures
    /// </summary>
    public class AssertionException : Exception
    {
        public AssertionException(string message) : base(message)
        {
        }
    }
}
