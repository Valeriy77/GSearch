namespace GSearch.Core.Models;

/// <summary>
/// Represents a paginated response for search results
/// </summary>
public class PaginatedSearchResponse
{
    /// <summary>
    /// The search query that was executed
    /// </summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>
    /// The current page number (1-based)
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Number of results per page
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Total number of results found
    /// </summary>
    public long TotalResults { get; set; }

    /// <summary>
    /// Total number of pages
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// The search results for this page
    /// </summary>
    public List<SearchResult> Results { get; set; } = new();

    /// <summary>
    /// Time taken to execute the search (in milliseconds)
    /// </summary>
    public long SearchTimeMs { get; set; }

    /// <summary>
    /// Indicates if there are more results available
    /// </summary>
    public bool HasNextPage => Page < TotalPages;

    /// <summary>
    /// Indicates if there is a previous page
    /// </summary>
    public bool HasPreviousPage => Page > 1;
}
