using GSearch.Core.Models;

namespace GSearch.Core.Interfaces;

/// <summary>
/// Interface for extracting content from HTML
/// </summary>
public interface IContentExtractor
{
    /// <summary>
    /// Extracts content and metadata from HTML
    /// </summary>
    CrawlResult ExtractContent(string url, string htmlContent);
}
