using System.Collections.Concurrent;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;
using GSearch.Core.Repositories;
using GSearch.Core.Services;
using GSearch.Crawler.Services;
using Microsoft.AspNetCore.Mvc;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddOpenApi();

// Configure HttpClient
builder.Services.AddHttpClient<IRobotsTxtParser, RobotsTxtParser>();
builder.Services.AddHttpClient<WebCrawlerService>();

// Register services
builder.Services.AddSingleton<IDocumentRepository, InMemoryDocumentRepository>();
builder.Services.AddSingleton<IRobotsTxtParser, RobotsTxtParser>();
builder.Services.AddSingleton<IContentExtractor, AngleSharpContentExtractor>();
builder.Services.AddScoped<WebCrawlerService>();

// In-memory job storage (replace with database in production)
var crawlJobs = new ConcurrentDictionary<string, CrawlJob>();

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

// Enable Prometheus metrics
app.UseMetricServer();
app.UseHttpMetrics();

// API Endpoints

// Start a new crawl job
app.MapPost("/api/crawler/jobs", (
    [FromServices] WebCrawlerService crawlerService,
    [FromBody] CrawlJob job,
    CancellationToken cancellationToken) =>
{
    try
    {
        // Validate job
        if (job.SeedUrls == null || job.SeedUrls.Count == 0)
        {
            return Results.BadRequest(new { error = "At least one seed URL is required" });
        }

        job.Id = Guid.NewGuid().ToString();
        job.Status = CrawlJobStatus.Pending;
        job.CreatedAt = DateTime.UtcNow;

        crawlJobs[job.Id] = job;

        // Start crawling in background
        _ = Task.Run(async () =>
        {
            var progress = new Progress<CrawlJob>(updatedJob =>
            {
                crawlJobs[job.Id] = updatedJob;
            });

            var completedJob = await crawlerService.ExecuteCrawlJobAsync(job, progress, CancellationToken.None);
            crawlJobs[job.Id] = completedJob;
        }, cancellationToken);

        return Results.Accepted($"/api/crawler/jobs/{job.Id}", job);
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.WithName("StartCrawlJob")
.WithDescription("Start a new crawl job")
.WithOpenApi();

// Get crawl job status
app.MapGet("/api/crawler/jobs/{jobId}", (string jobId) =>
{
    if (crawlJobs.TryGetValue(jobId, out var job))
    {
        return Results.Ok(job);
    }
    return Results.NotFound(new { error = "Job not found" });
})
.WithName("GetCrawlJob")
.WithDescription("Get status of a crawl job")
.WithOpenApi();

// List all crawl jobs
app.MapGet("/api/crawler/jobs", (
    [FromQuery] string? status = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 10) =>
{
    var jobs = crawlJobs.Values.AsEnumerable();

    // Filter by status if provided
    if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CrawlJobStatus>(status, true, out var statusEnum))
    {
        jobs = jobs.Where(j => j.Status == statusEnum);
    }

    var totalCount = jobs.Count();
    var paginatedJobs = jobs
        .OrderByDescending(j => j.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToList();

    return Results.Ok(new
    {
        jobs = paginatedJobs,
        page,
        pageSize,
        totalCount,
        totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
    });
})
.WithName("ListCrawlJobs")
.WithDescription("List all crawl jobs with optional filtering")
.WithOpenApi();

// Stop a crawl job
app.MapPost("/api/crawler/jobs/{jobId}/stop", (string jobId) =>
{
    if (crawlJobs.TryGetValue(jobId, out var job))
    {
        if (job.Status == CrawlJobStatus.Running)
        {
            job.Status = CrawlJobStatus.Stopped;
            job.CompletedAt = DateTime.UtcNow;
            crawlJobs[jobId] = job;
            return Results.Ok(job);
        }
        return Results.BadRequest(new { error = "Job is not running" });
    }
    return Results.NotFound(new { error = "Job not found" });
})
.WithName("StopCrawlJob")
.WithDescription("Stop a running crawl job")
.WithOpenApi();

// Submit a single URL for crawling
app.MapPost("/api/crawler/urls", async (
    [FromServices] WebCrawlerService crawlerService,
    [FromBody] UrlSubmission submission,
    CancellationToken cancellationToken) =>
{
    try
    {
        var result = await crawlerService.CrawlUrlAsync(
            submission.Url,
            submission.RespectRobotsTxt,
            submission.CrawlDelay,
            cancellationToken);

        return Results.Ok(result);
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.WithName("SubmitUrl")
.WithDescription("Submit a single URL for immediate crawling")
.WithOpenApi();

// Get crawler statistics
app.MapGet("/api/crawler/stats", () =>
{
    var stats = new
    {
        totalJobs = crawlJobs.Count,
        runningJobs = crawlJobs.Values.Count(j => j.Status == CrawlJobStatus.Running),
        completedJobs = crawlJobs.Values.Count(j => j.Status == CrawlJobStatus.Completed),
        failedJobs = crawlJobs.Values.Count(j => j.Status == CrawlJobStatus.Failed),
        totalPagesCrawled = crawlJobs.Values.Sum(j => j.PagesCrawled),
        totalPagesIndexed = crawlJobs.Values.Sum(j => j.PagesIndexed),
        totalErrors = crawlJobs.Values.Sum(j => j.ErrorCount)
    };

    return Results.Ok(stats);
})
.WithName("GetStats")
.WithDescription("Get crawler statistics")
.WithOpenApi();

// Health check
app.MapGet("/api/crawler/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    service = "GSearch.Crawler"
}))
.WithName("HealthCheck")
.WithDescription("Check if the crawler API is running")
.WithOpenApi();

app.Run();

// Request models
record UrlSubmission(
    string Url,
    bool RespectRobotsTxt = true,
    int CrawlDelay = 1000);
