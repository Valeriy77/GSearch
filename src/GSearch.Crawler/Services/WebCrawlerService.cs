using System.Collections.Concurrent;
using System.Diagnostics;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;
using Polly;
using Polly.Retry;

namespace GSearch.Crawler.Services;

/// <summary>
/// Web crawler service with politeness policies and rate limiting
/// </summary>
public class WebCrawlerService
{
    private readonly HttpClient _httpClient;
    private readonly IRobotsTxtParser _robotsTxtParser;
    private readonly IContentExtractor _contentExtractor;
    private readonly IDocumentRepository _documentRepository;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _domainSemaphores;
    private readonly ConcurrentDictionary<string, DateTime> _lastCrawlTime;
    private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;
    private readonly string _userAgent;

    public WebCrawlerService(
        HttpClient httpClient,
        IRobotsTxtParser robotsTxtParser,
        IContentExtractor contentExtractor,
        IDocumentRepository documentRepository,
        string userAgent = "GSearchBot/1.0")
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _robotsTxtParser = robotsTxtParser ?? throw new ArgumentNullException(nameof(robotsTxtParser));
        _contentExtractor = contentExtractor ?? throw new ArgumentNullException(nameof(contentExtractor));
        _documentRepository = documentRepository ?? throw new ArgumentNullException(nameof(documentRepository));
        _domainSemaphores = new ConcurrentDictionary<string, SemaphoreSlim>();
        _lastCrawlTime = new ConcurrentDictionary<string, DateTime>();
        _userAgent = userAgent;

        // Configure HTTP client
        _httpClient.DefaultRequestHeaders.Add("User-Agent", _userAgent);
        _httpClient.Timeout = TimeSpan.FromSeconds(30);

        // Configure retry policy
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode && (int)r.StatusCode >= 500)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    Console.WriteLine($"Retry {retryCount} after {timespan.TotalSeconds}s");
                });
    }

    /// <summary>
    /// Crawls a single URL and returns the result
    /// </summary>
    public async Task<CrawlResult> CrawlUrlAsync(
        string url,
        bool respectRobotsTxt = true,
        int crawlDelay = 1000,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new CrawlResult { Url = url };

        try
        {
            // Validate URL
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                result.Success = false;
                result.ErrorMessage = "Invalid URL";
                return result;
            }

            var domain = uri.Host;

            // Check robots.txt
            if (respectRobotsTxt)
            {
                var isAllowed = await _robotsTxtParser.IsAllowedAsync(url, _userAgent, cancellationToken);
                if (!isAllowed)
                {
                    result.Success = false;
                    result.ErrorMessage = "Blocked by robots.txt";
                    return result;
                }
            }

            // Enforce politeness delay
            await EnforceCrawlDelayAsync(domain, crawlDelay, cancellationToken);

            // Get domain semaphore (ensure only 1 concurrent request per domain)
            var semaphore = _domainSemaphores.GetOrAdd(domain, _ => new SemaphoreSlim(1, 1));

            await semaphore.WaitAsync(cancellationToken);
            try
            {
                // Fetch the page with retry policy
                var response = await _retryPolicy.ExecuteAsync(async () =>
                {
                    return await _httpClient.GetAsync(url, cancellationToken);
                });

                result.StatusCode = (int)response.StatusCode;
                result.ContentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;

                if (!response.IsSuccessStatusCode)
                {
                    result.Success = false;
                    result.ErrorMessage = $"HTTP {result.StatusCode}";
                    return result;
                }

                // Only process HTML content
                if (!result.ContentType.Contains("text/html"))
                {
                    result.Success = false;
                    result.ErrorMessage = $"Unsupported content type: {result.ContentType}";
                    return result;
                }

                // Read content
                var htmlContent = await response.Content.ReadAsStringAsync(cancellationToken);

                // Extract content using AngleSharp
                result = _contentExtractor.ExtractContent(url, htmlContent);
                result.StatusCode = (int)response.StatusCode;
                result.ContentType = result.ContentType;
            }
            finally
            {
                semaphore.Release();
                _lastCrawlTime[domain] = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            stopwatch.Stop();
            result.DurationMs = stopwatch.ElapsedMilliseconds;
        }

        return result;
    }

    /// <summary>
    /// Executes a full crawl job
    /// </summary>
    public async Task<CrawlJob> ExecuteCrawlJobAsync(
        CrawlJob job,
        IProgress<CrawlJob>? progress = null,
        CancellationToken cancellationToken = default)
    {
        job.Status = CrawlJobStatus.Running;
        job.StartedAt = DateTime.UtcNow;

        var queue = new UrlQueue();
        var allowedDomains = job.AllowedDomains.Select(d => d.ToLowerInvariant()).ToHashSet();

        // Enqueue seed URLs
        foreach (var seedUrl in job.SeedUrls)
        {
            await queue.EnqueueAsync(new CrawlTask
            {
                JobId = job.Id,
                Url = seedUrl,
                Depth = 0,
                Priority = 10
            }, cancellationToken);
        }

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                // Check if we've reached limits
                if (job.PagesCrawled >= job.MaxPages)
                {
                    break;
                }

                var task = await queue.DequeueAsync(cancellationToken);
                if (task == null)
                {
                    break; // Queue is empty
                }

                // Validate domain
                if (!IsUrlInAllowedDomains(task.Url, allowedDomains))
                {
                    continue;
                }

                // Crawl the URL
                var result = await CrawlUrlAsync(
                    task.Url,
                    job.RespectRobotsTxt,
                    job.CrawlDelay,
                    cancellationToken);

                job.PagesCrawled++;

                if (result.Success)
                {
                    // Index the document
                    var indexed = await IndexDocumentAsync(result, cancellationToken);
                    if (indexed)
                    {
                        job.PagesIndexed++;
                    }

                    // Enqueue discovered links if not at max depth
                    if (task.Depth < job.MaxDepth)
                    {
                        foreach (var link in result.LinksFound)
                        {
                            if (IsUrlInAllowedDomains(link, allowedDomains))
                            {
                                await queue.EnqueueAsync(new CrawlTask
                                {
                                    JobId = job.Id,
                                    Url = link,
                                    Depth = task.Depth + 1,
                                    ParentUrl = task.Url,
                                    Priority = 5
                                }, cancellationToken);
                            }
                        }
                    }
                }
                else
                {
                    job.ErrorCount++;
                }

                queue.MarkVisited(task.Url);

                // Report progress
                progress?.Report(job);
            }

            job.Status = CrawlJobStatus.Completed;
        }
        catch (OperationCanceledException)
        {
            job.Status = CrawlJobStatus.Stopped;
            job.ErrorMessage = "Job was cancelled";
        }
        catch (Exception ex)
        {
            job.Status = CrawlJobStatus.Failed;
            job.ErrorMessage = ex.Message;
        }
        finally
        {
            job.CompletedAt = DateTime.UtcNow;
            queue.Complete();
        }

        return job;
    }

    /// <summary>
    /// Indexes a crawled document
    /// </summary>
    private async Task<bool> IndexDocumentAsync(CrawlResult result, CancellationToken cancellationToken)
    {
        try
        {
            var document = new IndexedDocument
            {
                Id = Guid.NewGuid().ToString(),
                Url = result.Url,
                Title = result.Title,
                Content = result.TextContent,
                Description = result.Description,
                Domain = new Uri(result.Url).Host,
                Keywords = result.Keywords,
                IndexedAt = DateTime.UtcNow,
                LastModified = result.CrawledAt,
                Language = result.Language
            };

            return await _documentRepository.UpsertDocumentAsync(document, cancellationToken);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Enforces crawl delay for a domain
    /// </summary>
    private async Task EnforceCrawlDelayAsync(string domain, int delayMs, CancellationToken cancellationToken)
    {
        if (_lastCrawlTime.TryGetValue(domain, out var lastTime))
        {
            var elapsed = (DateTime.UtcNow - lastTime).TotalMilliseconds;
            var remaining = delayMs - elapsed;

            if (remaining > 0)
            {
                await Task.Delay((int)remaining, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Checks if a URL is in the allowed domains list
    /// </summary>
    private bool IsUrlInAllowedDomains(string url, HashSet<string> allowedDomains)
    {
        if (allowedDomains.Count == 0)
        {
            return true; // No restrictions
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var domain = uri.Host.ToLowerInvariant();
        return allowedDomains.Contains(domain) ||
               allowedDomains.Any(allowed => domain.EndsWith("." + allowed));
    }
}
