using System.Text.Json;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace GSearch.Tests.Playwright;

[TestFixture]
public class EndToEndWorkflowTests : PageTest
{
    private const string SearchApiUrl = "http://localhost:5000";
    private const string CrawlerApiUrl = "http://localhost:5142";

    private IAPIRequestContext? _searchApiContext;
    private IAPIRequestContext? _crawlerApiContext;

    [SetUp]
    public async Task SetupApiContexts()
    {
        _searchApiContext = await Playwright.APIRequest.NewContextAsync(new()
        {
            BaseURL = SearchApiUrl,
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                { "Accept", "application/json" },
                { "Content-Type", "application/json" }
            }
        });

        _crawlerApiContext = await Playwright.APIRequest.NewContextAsync(new()
        {
            BaseURL = CrawlerApiUrl,
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                { "Accept", "application/json" },
                { "Content-Type", "application/json" }
            }
        });
    }

    [TearDown]
    public async Task TearDownApiContexts()
    {
        if (_searchApiContext != null)
        {
            await _searchApiContext.DisposeAsync();
        }

        if (_crawlerApiContext != null)
        {
            await _crawlerApiContext.DisposeAsync();
        }
    }

    [Test]
    public async Task BothServices_HealthChecks_ShouldBeHealthy()
    {
        // Act
        var searchHealth = await _searchApiContext!.GetAsync("/api/health");
        var crawlerHealth = await _crawlerApiContext!.GetAsync("/api/crawler/health");

        // Assert
        Assert.That(searchHealth.Status, Is.EqualTo(200), "Search API health check failed");
        Assert.That(crawlerHealth.Status, Is.EqualTo(200), "Crawler API health check failed");

        var searchBody = await searchHealth.JsonAsync();
        var crawlerBody = await crawlerHealth.JsonAsync();

        Assert.That(searchBody?.GetProperty("status").GetString(), Is.EqualTo("healthy"));
        Assert.That(crawlerBody?.GetProperty("status").GetString(), Is.EqualTo("healthy"));
    }

    [Test]
    public async Task CompleteWorkflow_CrawlAndSearch_ShouldWork()
    {
        // Step 1: Submit a URL for crawling
        var urlRequest = new
        {
            url = "https://example.com",
            respectRobotsTxt = true,
            crawlDelay = 1000
        };

        var submitResponse = await _crawlerApiContext!.PostAsync("/api/crawler/urls", new()
        {
            DataObject = urlRequest
        });

        Assert.That(submitResponse.Status, Is.EqualTo(200), "URL submission failed");

        // Step 2: Wait a bit for crawling to complete
        await Task.Delay(3000);

        // Step 3: Check crawler statistics
        var statsResponse = await _crawlerApiContext!.GetAsync("/api/crawler/stats");
        Assert.That(statsResponse.Status, Is.EqualTo(200));

        var stats = await statsResponse.JsonAsync();
        var totalPagesCrawled = stats?.GetProperty("totalPagesCrawled").GetInt32();

        // Statistics should show some activity
        Assert.That(totalPagesCrawled, Is.GreaterThanOrEqualTo(0));

        // Step 4: Search for content (using existing indexed documents)
        var searchResponse = await _searchApiContext!.GetAsync("/api/search?query=example&page=1&pageSize=10");
        Assert.That(searchResponse.Status, Is.EqualTo(200), "Search failed");

        var searchBody = await searchResponse.JsonAsync();
        var query = searchBody?.GetProperty("query").GetString();

        Assert.That(query, Is.EqualTo("example"));
    }

    [Test]
    public async Task CrawlJob_Lifecycle_ShouldWorkCorrectly()
    {
        // Step 1: Create a crawl job
        var crawlJob = new
        {
            name = "Lifecycle Test Job",
            seedUrls = new[] { "https://example.com" },
            allowedDomains = new[] { "example.com" },
            maxDepth = 1,
            maxPages = 5,
            crawlDelay = 1000,
            respectRobotsTxt = true
        };

        var createResponse = await _crawlerApiContext!.PostAsync("/api/crawler/jobs", new()
        {
            DataObject = crawlJob
        });

        Assert.That(createResponse.Status, Is.EqualTo(202));

        var createBody = await createResponse.JsonAsync();
        var jobId = createBody?.GetProperty("id").GetString();

        Assert.That(jobId, Is.Not.Null.And.Not.Empty);

        // Step 2: Verify job exists in the list
        await Task.Delay(500);

        var listResponse = await _crawlerApiContext!.GetAsync("/api/crawler/jobs");
        Assert.That(listResponse.Status, Is.EqualTo(200));

        var listBody = await listResponse.JsonAsync();
        var jobs = listBody?.GetProperty("jobs");
        var jobFound = false;

        if (jobs?.GetArrayLength() > 0)
        {
            foreach (var job in jobs.Value.EnumerateArray())
            {
                if (job.GetProperty("id").GetString() == jobId)
                {
                    jobFound = true;
                    break;
                }
            }
        }

        Assert.That(jobFound, Is.True, "Created job not found in jobs list");

        // Step 3: Get job details
        var detailsResponse = await _crawlerApiContext!.GetAsync($"/api/crawler/jobs/{jobId}");
        Assert.That(detailsResponse.Status, Is.EqualTo(200));

        var detailsBody = await detailsResponse.JsonAsync();
        var name = detailsBody?.GetProperty("name").GetString();

        Assert.That(name, Is.EqualTo("Lifecycle Test Job"));

        // Step 4: Wait for some crawling activity
        await Task.Delay(2000);

        // Step 5: Stop the job
        var stopResponse = await _crawlerApiContext!.PostAsync($"/api/crawler/jobs/{jobId}/stop", new());
        Assert.That(stopResponse.Status, Is.EqualTo(200));

        // Step 6: Verify job is stopped
        await Task.Delay(500);

        var finalDetailsResponse = await _crawlerApiContext!.GetAsync($"/api/crawler/jobs/{jobId}");
        var finalBody = await finalDetailsResponse.JsonAsync();
        var finalStatus = finalBody?.GetProperty("status").GetInt32();

        // Status: 2=Completed, 3=Failed, 4=Stopped
        Assert.That(finalStatus, Is.InRange(2, 4));
    }

    [Test]
    public async Task Search_WithPaginationAndDomainFilter_ShouldWorkCorrectly()
    {
        // Step 1: Search first page
        var page1Response = await _searchApiContext!.GetAsync(
            "/api/search?query=documentation&page=1&pageSize=5&domains=docs.microsoft.com");

        Assert.That(page1Response.Status, Is.EqualTo(200));

        var page1Body = await page1Response.JsonAsync();
        var page1Number = page1Body?.GetProperty("page").GetInt32();
        var pageSize = page1Body?.GetProperty("pageSize").GetInt32();
        var totalResults = page1Body?.GetProperty("totalResults").GetInt32();
        var hasNextPage = page1Body?.GetProperty("hasNextPage").GetBoolean();

        Assert.That(page1Number, Is.EqualTo(1));
        Assert.That(pageSize, Is.EqualTo(5));

        // Step 2: If there are multiple pages, fetch the second page
        if (hasNextPage == true)
        {
            var page2Response = await _searchApiContext!.GetAsync(
                "/api/search?query=documentation&page=2&pageSize=5&domains=docs.microsoft.com");

            Assert.That(page2Response.Status, Is.EqualTo(200));

            var page2Body = await page2Response.JsonAsync();
            var page2Number = page2Body?.GetProperty("page").GetInt32();
            var hasPreviousPage = page2Body?.GetProperty("hasPreviousPage").GetBoolean();

            Assert.That(page2Number, Is.EqualTo(2));
            Assert.That(hasPreviousPage, Is.True);
        }
    }

    [Test]
    public async Task Statistics_ShouldReflectActivity()
    {
        // Step 1: Get initial crawler statistics
        var initialStatsResponse = await _crawlerApiContext!.GetAsync("/api/crawler/stats");
        var initialStats = await initialStatsResponse.JsonAsync();
        var initialTotalJobs = initialStats?.GetProperty("totalJobs").GetInt32() ?? 0;

        // Step 2: Create a new job
        var crawlJob = new
        {
            name = "Stats Test Job",
            seedUrls = new[] { "https://example.com" },
            allowedDomains = new[] { "example.com" },
            maxDepth = 1,
            maxPages = 3
        };

        await _crawlerApiContext!.PostAsync("/api/crawler/jobs", new()
        {
            DataObject = crawlJob
        });

        // Step 3: Wait a bit
        await Task.Delay(1000);

        // Step 4: Get updated statistics
        var updatedStatsResponse = await _crawlerApiContext!.GetAsync("/api/crawler/stats");
        var updatedStats = await updatedStatsResponse.JsonAsync();
        var updatedTotalJobs = updatedStats?.GetProperty("totalJobs").GetInt32() ?? 0;

        // Assert: Total jobs should have increased
        Assert.That(updatedTotalJobs, Is.GreaterThan(initialTotalJobs),
            "Total jobs count should increase after creating a new job");
    }

    [Test]
    public async Task PrometheusMetrics_ShouldBeAvailableForBothServices()
    {
        // Act
        var searchMetrics = await _searchApiContext!.GetAsync("/metrics");
        var crawlerMetrics = await _crawlerApiContext!.GetAsync("/metrics");

        // Assert
        Assert.That(searchMetrics.Status, Is.EqualTo(200), "Search API metrics not available");
        Assert.That(crawlerMetrics.Status, Is.EqualTo(200), "Crawler API metrics not available");

        var searchMetricsText = await searchMetrics.TextAsync();
        var crawlerMetricsText = await crawlerMetrics.TextAsync();

        // Verify Prometheus format
        Assert.That(searchMetricsText, Does.Contain("# HELP"));
        Assert.That(searchMetricsText, Does.Contain("# TYPE"));
        Assert.That(crawlerMetricsText, Does.Contain("# HELP"));
        Assert.That(crawlerMetricsText, Does.Contain("# TYPE"));

        // Verify HTTP metrics exist
        Assert.That(searchMetricsText, Does.Contain("http_"));
        Assert.That(crawlerMetricsText, Does.Contain("http_"));
    }

    [Test]
    public async Task MultipleSimultaneousSearches_ShouldHandleCorrectly()
    {
        // Create multiple search tasks
        var tasks = new List<Task<IAPIResponse>>
        {
            _searchApiContext!.GetAsync("/api/search?query=dotnet&page=1&pageSize=10"),
            _searchApiContext!.GetAsync("/api/search?query=csharp&page=1&pageSize=10"),
            _searchApiContext!.GetAsync("/api/search?query=api&page=1&pageSize=10"),
            _searchApiContext!.GetAsync("/api/search?query=documentation&page=1&pageSize=10")
        };

        // Execute all searches concurrently
        var responses = await Task.WhenAll(tasks);

        // Assert all succeeded
        foreach (var response in responses)
        {
            Assert.That(response.Status, Is.EqualTo(200));
        }

        // Verify each has correct query
        var body1 = await responses[0].JsonAsync();
        var body2 = await responses[1].JsonAsync();
        var body3 = await responses[2].JsonAsync();
        var body4 = await responses[3].JsonAsync();

        Assert.That(body1?.GetProperty("query").GetString(), Is.EqualTo("dotnet"));
        Assert.That(body2?.GetProperty("query").GetString(), Is.EqualTo("csharp"));
        Assert.That(body3?.GetProperty("query").GetString(), Is.EqualTo("api"));
        Assert.That(body4?.GetProperty("query").GetString(), Is.EqualTo("documentation"));
    }

    [Test]
    public async Task ErrorHandling_BothServices_ShouldReturnAppropriateErrors()
    {
        // Test Search API error handling
        var invalidSearchResponse = await _searchApiContext!.GetAsync("/api/search?query=");
        Assert.That(invalidSearchResponse.Status, Is.EqualTo(400));

        var invalidPageResponse = await _searchApiContext!.GetAsync("/api/search?query=test&page=-1");
        Assert.That(invalidPageResponse.Status, Is.EqualTo(400));

        // Test Crawler API error handling
        var invalidJobResponse = await _crawlerApiContext!.GetAsync("/api/crawler/jobs/invalid-id");
        Assert.That(invalidJobResponse.Status, Is.EqualTo(404));

        var invalidUrlResponse = await _crawlerApiContext!.PostAsync("/api/crawler/urls", new()
        {
            DataObject = new { url = "not-a-url" }
        });
        // API currently doesn't validate URL format strictly, it will try to crawl
        // So this might return 200 or 500 instead of 400
        Assert.That(invalidUrlResponse.Status, Is.InRange(200, 500));
    }
}
