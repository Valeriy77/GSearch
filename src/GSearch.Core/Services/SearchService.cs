using System.Diagnostics;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;

namespace GSearch.Core.Services;

/// <summary>
/// Implementation of the search service following Google-like search principles
/// </summary>
public class SearchService : ISearchService
{
    private readonly IDocumentRepository _documentRepository;

    public SearchService(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository ?? throw new ArgumentNullException(nameof(documentRepository));
    }

    public async Task<PaginatedSearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        // Validate request
        var (isValid, errorMessage) = request.Validate();
        if (!isValid)
        {
            throw new ArgumentException(errorMessage);
        }

        // Perform search
        var (documents, totalCount) = await _documentRepository.SearchDocumentsAsync(
            request.Query,
            request.Page,
            request.PageSize,
            request.AllowedDomains,
            cancellationToken);

        // Convert to search results and calculate relevance scores
        var searchResults = documents.Select(doc => ConvertToSearchResult(doc, request.Query)).ToList();

        stopwatch.Stop();

        // Build paginated response
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        return new PaginatedSearchResponse
        {
            Query = request.Query,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalResults = totalCount,
            TotalPages = totalPages,
            Results = searchResults,
            SearchTimeMs = stopwatch.ElapsedMilliseconds
        };
    }

    private SearchResult ConvertToSearchResult(IndexedDocument document, string query)
    {
        // Calculate relevance score based on various factors
        var relevanceScore = CalculateRelevanceScore(document, query);

        // Generate snippet from content
        var snippet = GenerateSnippet(document.Content, query, maxLength: 160);

        return new SearchResult
        {
            Id = document.Id,
            Title = document.Title,
            Url = document.Url,
            Snippet = snippet,
            Domain = document.Domain,
            RelevanceScore = relevanceScore,
            LastIndexed = document.IndexedAt,
            LastModified = document.LastModified
        };
    }

    private double CalculateRelevanceScore(IndexedDocument document, string query)
    {
        // Simple relevance scoring (can be enhanced with more sophisticated algorithms)
        var score = 0.0;
        var queryTerms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Title matching (highest weight)
        var titleLower = document.Title.ToLowerInvariant();
        foreach (var term in queryTerms)
        {
            if (titleLower.Contains(term))
            {
                score += 0.4;
            }
        }

        // Content matching (medium weight)
        var contentLower = document.Content.ToLowerInvariant();
        foreach (var term in queryTerms)
        {
            if (contentLower.Contains(term))
            {
                score += 0.2;
            }
        }

        // Keywords matching (medium weight)
        foreach (var term in queryTerms)
        {
            if (document.Keywords.Any(k => k.ToLowerInvariant().Contains(term)))
            {
                score += 0.3;
            }
        }

        // Description matching (low weight)
        var descriptionLower = document.Description.ToLowerInvariant();
        foreach (var term in queryTerms)
        {
            if (descriptionLower.Contains(term))
            {
                score += 0.1;
            }
        }

        // Normalize score to 0-1 range
        return Math.Min(1.0, score);
    }

    private string GenerateSnippet(string content, string query, int maxLength = 160)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var queryTerms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var contentLower = content.ToLowerInvariant();

        // Try to find the first occurrence of any query term
        var bestPosition = -1;
        foreach (var term in queryTerms)
        {
            var position = contentLower.IndexOf(term);
            if (position >= 0 && (bestPosition < 0 || position < bestPosition))
            {
                bestPosition = position;
            }
        }

        // If no match found, start from the beginning
        if (bestPosition < 0)
        {
            bestPosition = 0;
        }

        // Calculate snippet boundaries
        var startPos = Math.Max(0, bestPosition - 50);
        var length = Math.Min(maxLength, content.Length - startPos);

        var snippet = content.Substring(startPos, length).Trim();

        // Add ellipsis if truncated
        if (startPos > 0)
        {
            snippet = "..." + snippet;
        }
        if (startPos + length < content.Length)
        {
            snippet += "...";
        }

        return snippet;
    }
}
