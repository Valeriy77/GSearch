using GSearch.Core.Interfaces;
using GSearch.Core.Models;
using GSearch.Core.Repositories;
using GSearch.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddOpenApi();

// Register application services
builder.Services.AddSingleton<IDocumentRepository, InMemoryDocumentRepository>();
builder.Services.AddScoped<ISearchService, SearchService>();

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

// Search API endpoints
app.MapGet("/api/search", async (
    [FromServices] ISearchService searchService,
    [FromQuery] string query,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string? domains = null,
    CancellationToken cancellationToken = default) =>
{
    try
    {
        // Parse allowed domains if provided
        List<string>? allowedDomains = null;
        if (!string.IsNullOrWhiteSpace(domains))
        {
            allowedDomains = domains.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(d => d.Trim())
                .ToList();
        }

        var searchRequest = new SearchRequest
        {
            Query = query ?? string.Empty,
            Page = page,
            PageSize = pageSize,
            AllowedDomains = allowedDomains
        };

        var result = await searchService.SearchAsync(searchRequest, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "An error occurred while processing the search request");
    }
})
.WithName("Search")
.WithDescription("Search for documents with pagination and domain filtering")
.WithOpenApi();

app.MapPost("/api/search", async (
    [FromServices] ISearchService searchService,
    [FromBody] SearchRequest request,
    CancellationToken cancellationToken = default) =>
{
    try
    {
        var result = await searchService.SearchAsync(request, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: 500,
            title: "An error occurred while processing the search request");
    }
})
.WithName("SearchPost")
.WithDescription("Search for documents using POST with full request body")
.WithOpenApi();

// Health check endpoint
app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    service = "GSearch.SearchApi"
}))
.WithName("HealthCheck")
.WithDescription("Check if the API is running")
.WithOpenApi();

app.Run();
