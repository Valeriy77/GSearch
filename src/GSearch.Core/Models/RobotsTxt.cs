namespace GSearch.Core.Models;

/// <summary>
/// Represents parsed robots.txt content for a domain
/// </summary>
public class RobotsTxt
{
    /// <summary>
    /// Domain this robots.txt belongs to
    /// </summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>
    /// Raw content of robots.txt
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Parsed rules
    /// </summary>
    public List<RobotRule> Rules { get; set; } = new();

    /// <summary>
    /// Crawl delay in milliseconds (from Crawl-delay directive)
    /// </summary>
    public int? CrawlDelay { get; set; }

    /// <summary>
    /// Sitemap URLs found in robots.txt
    /// </summary>
    public List<string> Sitemaps { get; set; } = new();

    /// <summary>
    /// When this robots.txt was fetched
    /// </summary>
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this cached robots.txt expires
    /// </summary>
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(1);

    /// <summary>
    /// Checks if a URL is allowed to be crawled
    /// </summary>
    public bool IsAllowed(string path, string userAgent = "*")
    {
        var applicableRules = Rules
            .Where(r => r.UserAgent == userAgent || r.UserAgent == "*")
            .OrderBy(r => r.UserAgent == "*" ? 1 : 0) // Specific user-agent first
            .ToList();

        foreach (var rule in applicableRules)
        {
            if (PathMatches(path, rule.Path))
            {
                return rule.Allow;
            }
        }

        // Default: allow
        return true;
    }

    private bool PathMatches(string path, string pattern)
    {
        // Simple pattern matching (can be enhanced with wildcards)
        if (pattern.EndsWith("*"))
        {
            return path.StartsWith(pattern.TrimEnd('*'));
        }
        return path.StartsWith(pattern);
    }
}

/// <summary>
/// Represents a single rule from robots.txt
/// </summary>
public class RobotRule
{
    /// <summary>
    /// User-agent this rule applies to
    /// </summary>
    public string UserAgent { get; set; } = "*";

    /// <summary>
    /// Path pattern
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Whether to allow (true) or disallow (false)
    /// </summary>
    public bool Allow { get; set; }
}
