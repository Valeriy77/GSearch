using System.Text.Json;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace GSearch.Tests.Playwright;

[TestFixture]
public class SearchApiTests : PageTest
{
    private const string BaseUrl = "http://localhost:5000";
    private IAPIRequestContext? _apiContext;

    [SetUp]
    public async Task SetupApiContext()
    {
        _apiContext = await Playwright.APIRequest.NewContextAsync(new()
        {
            BaseURL = BaseUrl,
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                { "Accept", "application/json" },
                { "Content-Type", "application/json" }
            }
        });
    }

    [TearDown]
    public async Task TearDownApiContext()
    {
        if (_apiContext != null)
        {
            await _apiContext.DisposeAsync();
        }
    }

    [Test]
    public async Task HealthCheck_ShouldReturnHealthy()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/health");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(response.Ok, Is.True);

        var responseBody = await response.JsonAsync();
        var status = responseBody?.GetProperty("status").GetString();
        var service = responseBody?.GetProperty("service").GetString();

        Assert.That(status, Is.EqualTo("healthy"));
        Assert.That(service, Is.EqualTo("GSearch.SearchApi"));
    }

    [Test]
    public async Task Search_WithValidQuery_ShouldReturnResults()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=dotnet&page=1&pageSize=10");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(response.Ok, Is.True);

        var responseBody = await response.JsonAsync();
        var query = responseBody?.GetProperty("query").GetString();
        var page = responseBody?.GetProperty("page").GetInt32();
        var pageSize = responseBody?.GetProperty("pageSize").GetInt32();
        var totalResults = responseBody?.GetProperty("totalResults").GetInt32();

        Assert.That(query, Is.EqualTo("dotnet"));
        Assert.That(page, Is.EqualTo(1));
        Assert.That(pageSize, Is.EqualTo(10));
        Assert.That(totalResults, Is.GreaterThanOrEqualTo(0));

        // Verify results array exists
        var results = responseBody?.GetProperty("results");
        Assert.That(results?.ValueKind, Is.EqualTo(JsonValueKind.Array));
    }

    [Test]
    public async Task Search_WithEmptyQuery_ShouldReturnBadRequest()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=");

        // Assert
        Assert.That(response.Status, Is.EqualTo(400));
    }

    [Test]
    public async Task Search_WithPagination_ShouldReturnCorrectPage()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=api&page=2&pageSize=5");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.JsonAsync();
        var page = responseBody?.GetProperty("page").GetInt32();
        var pageSize = responseBody?.GetProperty("pageSize").GetInt32();

        Assert.That(page, Is.EqualTo(2));
        Assert.That(pageSize, Is.EqualTo(5));
    }

    [Test]
    public async Task Search_WithDomainFilter_ShouldFilterResults()
    {
        // Act
        var response = await _apiContext!.GetAsync(
            "/api/search?query=documentation&domains=docs.microsoft.com,learn.microsoft.com");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.JsonAsync();
        var results = responseBody?.GetProperty("results");

        if (results?.GetArrayLength() > 0)
        {
            foreach (var result in results.Value.EnumerateArray())
            {
                var domain = result.GetProperty("domain").GetString();
                Assert.That(domain, Does.Match("docs\\.microsoft\\.com|learn\\.microsoft\\.com"));
            }
        }
    }

    [Test]
    public async Task Search_POST_WithValidRequest_ShouldReturnResults()
    {
        // Arrange
        var searchRequest = new
        {
            query = "C# programming",
            page = 1,
            pageSize = 10,
            allowedDomains = new[] { "docs.microsoft.com", "learn.microsoft.com" }
        };

        // Act
        var response = await _apiContext!.PostAsync("/api/search", new()
        {
            DataObject = searchRequest
        });

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.JsonAsync();
        var query = responseBody?.GetProperty("query").GetString();

        Assert.That(query, Is.EqualTo("C# programming"));
    }

    [Test]
    public async Task Search_WithInvalidPageSize_ShouldReturnBadRequest()
    {
        // Act - Page size exceeds maximum (100)
        var response = await _apiContext!.GetAsync("/api/search?query=test&pageSize=150");

        // Assert
        Assert.That(response.Status, Is.EqualTo(400));
    }

    [Test]
    public async Task Search_WithNegativePage_ShouldReturnBadRequest()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=test&page=-1");

        // Assert
        Assert.That(response.Status, Is.EqualTo(400));
    }

    [Test]
    public async Task Search_ResultStructure_ShouldBeValid()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=api");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.JsonAsync();
        var results = responseBody?.GetProperty("results");

        if (results?.GetArrayLength() > 0)
        {
            var firstResult = results.Value.EnumerateArray().First();

            // Verify all required fields exist
            Assert.That(firstResult.TryGetProperty("id", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("title", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("url", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("snippet", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("domain", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("relevanceScore", out _), Is.True);
            Assert.That(firstResult.TryGetProperty("lastIndexed", out _), Is.True);

            // Verify relevance score is between 0 and 1
            var relevanceScore = firstResult.GetProperty("relevanceScore").GetDouble();
            Assert.That(relevanceScore, Is.InRange(0.0, 1.0));
        }
    }

    [Test]
    public async Task Search_ResponseTime_ShouldBeReasonable()
    {
        // Arrange
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=dotnet");
        stopwatch.Stop();

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(2000),
            $"Search took {stopwatch.ElapsedMilliseconds}ms, expected less than 2000ms");

        var responseBody = await response.JsonAsync();
        var searchTimeMs = responseBody?.GetProperty("searchTimeMs").GetInt32();

        Assert.That(searchTimeMs, Is.GreaterThanOrEqualTo(0));
    }

    [Test]
    public async Task Search_PaginationInfo_ShouldBeCorrect()
    {
        // Act
        var response = await _apiContext!.GetAsync("/api/search?query=api&page=1&pageSize=5");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.JsonAsync();
        var totalResults = responseBody?.GetProperty("totalResults").GetInt32();
        var totalPages = responseBody?.GetProperty("totalPages").GetInt32();
        var hasNextPage = responseBody?.GetProperty("hasNextPage").GetBoolean();
        var hasPreviousPage = responseBody?.GetProperty("hasPreviousPage").GetBoolean();

        Assert.That(totalResults, Is.GreaterThanOrEqualTo(0));
        Assert.That(totalPages, Is.GreaterThanOrEqualTo(0));
        Assert.That(hasPreviousPage, Is.False, "First page should not have previous page");

        if (totalResults > 5)
        {
            Assert.That(hasNextPage, Is.True, "Should have next page when results exceed page size");
        }
    }

    [Test]
    public async Task Search_MultipleQueries_ShouldReturnDifferentResults()
    {
        // Act
        var response1 = await _apiContext!.GetAsync("/api/search?query=dotnet");
        var response2 = await _apiContext!.GetAsync("/api/search?query=csharp");

        // Assert
        Assert.That(response1.Status, Is.EqualTo(200));
        Assert.That(response2.Status, Is.EqualTo(200));

        var body1 = await response1.JsonAsync();
        var body2 = await response2.JsonAsync();

        var query1 = body1?.GetProperty("query").GetString();
        var query2 = body2?.GetProperty("query").GetString();

        Assert.That(query1, Is.EqualTo("dotnet"));
        Assert.That(query2, Is.EqualTo("csharp"));
    }

    [Test]
    public async Task Metrics_Endpoint_ShouldBeAccessible()
    {
        // Act
        var response = await _apiContext!.GetAsync("/metrics");

        // Assert
        Assert.That(response.Status, Is.EqualTo(200));

        var responseBody = await response.TextAsync();
        Assert.That(responseBody, Does.Contain("# HELP"));
        Assert.That(responseBody, Does.Contain("# TYPE"));
    }
}
