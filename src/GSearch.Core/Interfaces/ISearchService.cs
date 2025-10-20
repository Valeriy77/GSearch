using GSearch.Core.Models;

namespace GSearch.Core.Interfaces;

/// <summary>
/// Interface for the search service that performs document searches
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Searches for documents matching the query
    /// </summary>
    /// <param name="request">The search request with query and pagination</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated search response</returns>
    Task<PaginatedSearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);
}
