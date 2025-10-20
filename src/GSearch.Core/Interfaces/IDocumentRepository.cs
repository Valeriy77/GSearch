using GSearch.Core.Models;

namespace GSearch.Core.Interfaces;

/// <summary>
/// Interface for document storage and retrieval
/// </summary>
public interface IDocumentRepository
{
    /// <summary>
    /// Searches for documents matching the query with pagination
    /// </summary>
    /// <param name="query">Search query</param>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Number of results per page</param>
    /// <param name="allowedDomains">Optional list of allowed domains to filter by</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Tuple containing matching documents and total count</returns>
    Task<(List<IndexedDocument> Documents, long TotalCount)> SearchDocumentsAsync(
        string query,
        int page,
        int pageSize,
        List<string>? allowedDomains = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a document by its ID
    /// </summary>
    Task<IndexedDocument?> GetDocumentByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or updates a document in the repository
    /// </summary>
    Task<bool> UpsertDocumentAsync(IndexedDocument document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a document by its ID
    /// </summary>
    Task<bool> DeleteDocumentAsync(string id, CancellationToken cancellationToken = default);
}
