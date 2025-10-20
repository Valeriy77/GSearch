using System.Collections.Concurrent;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;

namespace GSearch.Core.Services;

/// <summary>
/// Parser for robots.txt files with caching
/// </summary>
public class RobotsTxtParser : IRobotsTxtParser
{
    private readonly HttpClient _httpClient;
    private readonly ConcurrentDictionary<string, RobotsTxt> _cache = new();

    public RobotsTxtParser(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<RobotsTxt> FetchAndParseAsync(string domain, CancellationToken cancellationToken = default)
    {
        // Check cache first
        if (_cache.TryGetValue(domain, out var cached))
        {
            if (cached.ExpiresAt > DateTime.UtcNow)
            {
                return cached;
            }
        }

        // Fetch robots.txt
        var robotsUrl = $"https://{domain}/robots.txt";
        try
        {
            var response = await _httpClient.GetAsync(robotsUrl, cancellationToken);
            var content = response.IsSuccessStatusCode
                ? await response.Content.ReadAsStringAsync(cancellationToken)
                : string.Empty;

            var robotsTxt = Parse(domain, content);
            _cache[domain] = robotsTxt;
            return robotsTxt;
        }
        catch
        {
            // If we can't fetch robots.txt, return permissive default
            var robotsTxt = new RobotsTxt
            {
                Domain = domain,
                Content = string.Empty,
                FetchedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            _cache[domain] = robotsTxt;
            return robotsTxt;
        }
    }

    public RobotsTxt Parse(string domain, string content)
    {
        var robotsTxt = new RobotsTxt
        {
            Domain = domain,
            Content = content,
            FetchedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };

        if (string.IsNullOrWhiteSpace(content))
        {
            return robotsTxt;
        }

        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string? currentUserAgent = null;

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();

            // Skip comments and empty lines
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var colonIndex = line.IndexOf(':');
            if (colonIndex < 0)
            {
                continue;
            }

            var directive = line.Substring(0, colonIndex).Trim().ToLowerInvariant();
            var value = line.Substring(colonIndex + 1).Trim();

            switch (directive)
            {
                case "user-agent":
                    currentUserAgent = value;
                    break;

                case "disallow":
                    if (!string.IsNullOrWhiteSpace(currentUserAgent) && !string.IsNullOrWhiteSpace(value))
                    {
                        robotsTxt.Rules.Add(new RobotRule
                        {
                            UserAgent = currentUserAgent,
                            Path = value,
                            Allow = false
                        });
                    }
                    break;

                case "allow":
                    if (!string.IsNullOrWhiteSpace(currentUserAgent) && !string.IsNullOrWhiteSpace(value))
                    {
                        robotsTxt.Rules.Add(new RobotRule
                        {
                            UserAgent = currentUserAgent,
                            Path = value,
                            Allow = true
                        });
                    }
                    break;

                case "crawl-delay":
                    if (int.TryParse(value, out var delay))
                    {
                        robotsTxt.CrawlDelay = delay * 1000; // Convert to milliseconds
                    }
                    break;

                case "sitemap":
                    if (Uri.TryCreate(value, UriKind.Absolute, out _))
                    {
                        robotsTxt.Sitemaps.Add(value);
                    }
                    break;
            }
        }

        return robotsTxt;
    }

    public async Task<bool> IsAllowedAsync(string url, string userAgent = "*", CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var domain = uri.Host;
        var robotsTxt = await FetchAndParseAsync(domain, cancellationToken);

        return robotsTxt.IsAllowed(uri.PathAndQuery, userAgent);
    }
}
