namespace GSearch.Core.Models;

/// <summary>
/// Represents a single URL to be crawled
/// </summary>
public class CrawlTask
{
    /// <summary>
    /// Unique identifier for the crawl task
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The crawl job this task belongs to
    /// </summary>
    public string JobId { get; set; } = string.Empty;

    /// <summary>
    /// URL to crawl
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Priority for crawling (higher = more important)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Depth from the seed URL (0 = seed URL)
    /// </summary>
    public int Depth { get; set; } = 0;

    /// <summary>
    /// Current status of the crawl task
    /// </summary>
    public CrawlTaskStatus Status { get; set; } = CrawlTaskStatus.Pending;

    /// <summary>
    /// Number of retry attempts made
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Parent URL that linked to this URL
    /// </summary>
    public string? ParentUrl { get; set; }

    /// <summary>
    /// When this task was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this task was last attempted
    /// </summary>
    public DateTime? LastAttemptAt { get; set; }

    /// <summary>
    /// When this task should be attempted next
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>
    /// Error message if crawl failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Status of a crawl task
/// </summary>
public enum CrawlTaskStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Skipped
}
