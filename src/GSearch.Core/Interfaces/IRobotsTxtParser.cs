using GSearch.Core.Models;

namespace GSearch.Core.Interfaces;

/// <summary>
/// Interface for parsing and validating robots.txt files
/// </summary>
public interface IRobotsTxtParser
{
    /// <summary>
    /// Fetches and parses robots.txt for a domain
    /// </summary>
    Task<RobotsTxt> FetchAndParseAsync(string domain, CancellationToken cancellationToken = default);

    /// <summary>
    /// Parses robots.txt content
    /// </summary>
    RobotsTxt Parse(string domain, string content);

    /// <summary>
    /// Checks if a URL is allowed to be crawled
    /// </summary>
    Task<bool> IsAllowedAsync(string url, string userAgent = "*", CancellationToken cancellationToken = default);
}
