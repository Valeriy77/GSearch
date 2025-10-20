namespace GSearch.Core.Models;

/// <summary>
/// Represents a crawl job that manages the crawling of multiple URLs
/// </summary>
public class CrawlJob
{
    /// <summary>
    /// Unique identifier for the crawl job
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Name/description of the crawl job
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Current status of the crawl job
    /// </summary>
    public CrawlJobStatus Status { get; set; } = CrawlJobStatus.Pending;

    /// <summary>
    /// Initial URLs to start crawling from
    /// </summary>
    public List<string> SeedUrls { get; set; } = new();

    /// <summary>
    /// Domains allowed to crawl (whitelist)
    /// </summary>
    public List<string> AllowedDomains { get; set; } = new();

    /// <summary>
    /// Maximum depth to crawl from seed URLs
    /// </summary>
    public int MaxDepth { get; set; } = 3;

    /// <summary>
    /// Maximum number of pages to crawl in this job
    /// </summary>
    public int MaxPages { get; set; } = 1000;

    /// <summary>
    /// Delay between requests to the same domain (milliseconds)
    /// </summary>
    public int CrawlDelay { get; set; } = 1000;

    /// <summary>
    /// Whether to respect robots.txt
    /// </summary>
    public bool RespectRobotsTxt { get; set; } = true;

    /// <summary>
    /// Statistics: Number of pages crawled
    /// </summary>
    public int PagesCrawled { get; set; }

    /// <summary>
    /// Statistics: Number of pages indexed
    /// </summary>
    public int PagesIndexed { get; set; }

    /// <summary>
    /// Statistics: Number of errors encountered
    /// </summary>
    public int ErrorCount { get; set; }

    /// <summary>
    /// When the job was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the job started
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// When the job completed
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Error message if job failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Status of a crawl job
/// </summary>
public enum CrawlJobStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Stopped,
    Paused
}
