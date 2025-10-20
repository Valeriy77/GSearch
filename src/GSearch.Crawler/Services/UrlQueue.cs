using System.Collections.Concurrent;
using System.Threading.Channels;
using GSearch.Core.Models;

namespace GSearch.Crawler.Services;

/// <summary>
/// Priority-based URL queue for managing crawl tasks
/// </summary>
public class UrlQueue
{
    private readonly Channel<CrawlTask> _channel;
    private readonly ConcurrentDictionary<string, bool> _visited;
    private readonly ConcurrentDictionary<string, bool> _queued;

    public UrlQueue(int capacity = 10000)
    {
        _channel = Channel.CreateBounded<CrawlTask>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        });
        _visited = new ConcurrentDictionary<string, bool>();
        _queued = new ConcurrentDictionary<string, bool>();
    }

    /// <summary>
    /// Adds a URL to the queue if not already visited or queued
    /// </summary>
    public async Task<bool> EnqueueAsync(CrawlTask task, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = NormalizeUrl(task.Url);

        // Check if already visited or queued
        if (_visited.ContainsKey(normalizedUrl) || _queued.ContainsKey(normalizedUrl))
        {
            return false;
        }

        // Mark as queued
        if (!_queued.TryAdd(normalizedUrl, true))
        {
            return false;
        }

        await _channel.Writer.WriteAsync(task, cancellationToken);
        return true;
    }

    /// <summary>
    /// Gets the next URL to crawl
    /// </summary>
    public async Task<CrawlTask?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        if (await _channel.Reader.WaitToReadAsync(cancellationToken))
        {
            if (_channel.Reader.TryRead(out var task))
            {
                var normalizedUrl = NormalizeUrl(task.Url);
                _queued.TryRemove(normalizedUrl, out _);
                return task;
            }
        }

        return null;
    }

    /// <summary>
    /// Marks a URL as visited
    /// </summary>
    public void MarkVisited(string url)
    {
        var normalizedUrl = NormalizeUrl(url);
        _visited.TryAdd(normalizedUrl, true);
        _queued.TryRemove(normalizedUrl, out _);
    }

    /// <summary>
    /// Checks if a URL has been visited
    /// </summary>
    public bool IsVisited(string url)
    {
        var normalizedUrl = NormalizeUrl(url);
        return _visited.ContainsKey(normalizedUrl);
    }

    /// <summary>
    /// Gets the number of URLs in the queue
    /// </summary>
    public int QueuedCount => _channel.Reader.Count;

    /// <summary>
    /// Gets the number of visited URLs
    /// </summary>
    public int VisitedCount => _visited.Count;

    /// <summary>
    /// Completes the queue (no more items will be added)
    /// </summary>
    public void Complete()
    {
        _channel.Writer.Complete();
    }

    /// <summary>
    /// Normalizes URL for comparison (remove fragment, lowercase)
    /// </summary>
    private string NormalizeUrl(string url)
    {
        try
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                // Remove fragment and normalize
                var normalized = new UriBuilder(uri)
                {
                    Fragment = string.Empty
                }.Uri.ToString().ToLowerInvariant();

                // Remove trailing slash
                return normalized.TrimEnd('/');
            }

            return url.ToLowerInvariant().TrimEnd('/');
        }
        catch
        {
            return url.ToLowerInvariant().TrimEnd('/');
        }
    }

    /// <summary>
    /// Clears all data (for restarting)
    /// </summary>
    public void Clear()
    {
        _visited.Clear();
        _queued.Clear();
        // Note: Can't clear the channel, need to create a new one
    }
}
