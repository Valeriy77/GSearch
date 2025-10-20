namespace GSearch.Core.Models;

/// <summary>
/// Represents a single search result item
/// </summary>
public class SearchResult
{
    /// <summary>
    /// Unique identifier for the search result
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// The title of the page
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The URL of the page
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Snippet/description of the page content
    /// </summary>
    public string Snippet { get; set; } = string.Empty;

    /// <summary>
    /// The domain from which this result came
    /// </summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>
    /// Relevance score (0-1, higher is more relevant)
    /// </summary>
    public double RelevanceScore { get; set; }

    /// <summary>
    /// When this page was last indexed
    /// </summary>
    public DateTime LastIndexed { get; set; }

    /// <summary>
    /// When this page was last modified
    /// </summary>
    public DateTime? LastModified { get; set; }
}
