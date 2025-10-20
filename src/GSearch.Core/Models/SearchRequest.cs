namespace GSearch.Core.Models;

/// <summary>
/// Represents a search request with query and pagination parameters
/// </summary>
public class SearchRequest
{
    /// <summary>
    /// The search query string
    /// </summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>
    /// Page number (1-based, default: 1)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of results per page (default: 10, max: 100)
    /// </summary>
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// Optional filter to restrict search to specific domains
    /// </summary>
    public List<string>? AllowedDomains { get; set; }

    /// <summary>
    /// Validates the search request parameters
    /// </summary>
    public (bool IsValid, string ErrorMessage) Validate()
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            return (false, "Query cannot be empty");
        }

        if (Query.Length > 500)
        {
            return (false, "Query is too long (max 500 characters)");
        }

        if (Page < 1)
        {
            return (false, "Page must be greater than 0");
        }

        if (PageSize < 1 || PageSize > 100)
        {
            return (false, "PageSize must be between 1 and 100");
        }

        return (true, string.Empty);
    }
}
