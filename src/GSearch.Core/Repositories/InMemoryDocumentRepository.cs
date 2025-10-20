using System.Collections.Concurrent;
using GSearch.Core.Interfaces;
using GSearch.Core.Models;

namespace GSearch.Core.Repositories;

/// <summary>
/// In-memory implementation of document repository for development and testing
/// </summary>
public class InMemoryDocumentRepository : IDocumentRepository
{
    private readonly ConcurrentDictionary<string, IndexedDocument> _documents = new();

    public InMemoryDocumentRepository()
    {
        // Seed with some sample data
        SeedSampleData();
    }

    public Task<(List<IndexedDocument> Documents, long TotalCount)> SearchDocumentsAsync(
        string query,
        int page,
        int pageSize,
        List<string>? allowedDomains = null,
        CancellationToken cancellationToken = default)
    {
        var queryTerms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Filter documents
        var filteredDocuments = _documents.Values.AsEnumerable();

        // Apply domain filter if specified
        if (allowedDomains != null && allowedDomains.Count > 0)
        {
            var domainsLower = allowedDomains.Select(d => d.ToLowerInvariant()).ToHashSet();
            filteredDocuments = filteredDocuments.Where(doc => domainsLower.Contains(doc.Domain.ToLowerInvariant()));
        }

        // Search and score documents
        var scoredDocuments = filteredDocuments
            .Select(doc => new
            {
                Document = doc,
                Score = CalculateMatchScore(doc, queryTerms)
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ToList();

        var totalCount = scoredDocuments.Count;

        // Apply pagination
        var paginatedDocuments = scoredDocuments
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => x.Document)
            .ToList();

        return Task.FromResult((paginatedDocuments, (long)totalCount));
    }

    public Task<IndexedDocument?> GetDocumentByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        _documents.TryGetValue(id, out var document);
        return Task.FromResult(document);
    }

    public Task<bool> UpsertDocumentAsync(IndexedDocument document, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(document.Id))
        {
            document.Id = Guid.NewGuid().ToString();
        }

        _documents[document.Id] = document;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteDocumentAsync(string id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_documents.TryRemove(id, out _));
    }

    private double CalculateMatchScore(IndexedDocument document, string[] queryTerms)
    {
        var score = 0.0;

        var titleLower = document.Title.ToLowerInvariant();
        var contentLower = document.Content.ToLowerInvariant();
        var descriptionLower = document.Description.ToLowerInvariant();

        foreach (var term in queryTerms)
        {
            // Title matches (highest weight)
            if (titleLower.Contains(term))
            {
                score += 10.0;
            }

            // Keyword exact matches (high weight)
            if (document.Keywords.Any(k => k.ToLowerInvariant() == term))
            {
                score += 8.0;
            }

            // Description matches (medium weight)
            if (descriptionLower.Contains(term))
            {
                score += 5.0;
            }

            // Content matches (lower weight)
            if (contentLower.Contains(term))
            {
                score += 3.0;
            }
        }

        return score;
    }

    private void SeedSampleData()
    {
        var sampleDocuments = new[]
        {
            new IndexedDocument
            {
                Id = "1",
                Url = "https://docs.microsoft.com/dotnet/csharp",
                Title = "C# Programming Guide",
                Domain = "docs.microsoft.com",
                Description = "Learn C# programming with Microsoft's official documentation",
                Content = "C# is a modern, object-oriented programming language developed by Microsoft. It is widely used for building Windows applications, web services, and games.",
                Keywords = new List<string> { "csharp", "programming", "microsoft", "dotnet" },
                IndexedAt = DateTime.UtcNow.AddDays(-1),
                LastModified = DateTime.UtcNow.AddDays(-2),
                Language = "en"
            },
            new IndexedDocument
            {
                Id = "2",
                Url = "https://docs.microsoft.com/dotnet/core",
                Title = ".NET Core Documentation",
                Domain = "docs.microsoft.com",
                Description = "Official .NET Core documentation and tutorials",
                Content = ".NET Core is a cross-platform, open-source framework for building modern applications. It supports Windows, Linux, and macOS.",
                Keywords = new List<string> { "dotnet", "core", "framework", "cross-platform" },
                IndexedAt = DateTime.UtcNow.AddDays(-1),
                LastModified = DateTime.UtcNow.AddDays(-3),
                Language = "en"
            },
            new IndexedDocument
            {
                Id = "3",
                Url = "https://learn.microsoft.com/aspnet/core",
                Title = "ASP.NET Core Web API",
                Domain = "learn.microsoft.com",
                Description = "Build RESTful web APIs with ASP.NET Core",
                Content = "ASP.NET Core is a framework for building web applications and APIs. It provides excellent performance and supports modern web development practices.",
                Keywords = new List<string> { "aspnet", "webapi", "rest", "api" },
                IndexedAt = DateTime.UtcNow.AddHours(-12),
                LastModified = DateTime.UtcNow.AddDays(-1),
                Language = "en"
            },
            new IndexedDocument
            {
                Id = "4",
                Url = "https://github.com/dotnet/core",
                Title = ".NET Core GitHub Repository",
                Domain = "github.com",
                Description = "Official .NET Core GitHub repository with source code and issues",
                Content = "The .NET Core repository contains the source code for the .NET Core runtime, libraries, and tools. Contribute to .NET Core development.",
                Keywords = new List<string> { "dotnet", "opensource", "github", "repository" },
                IndexedAt = DateTime.UtcNow.AddHours(-6),
                LastModified = DateTime.UtcNow.AddHours(-12),
                Language = "en"
            },
            new IndexedDocument
            {
                Id = "5",
                Url = "https://stackoverflow.com/questions/tagged/c%23",
                Title = "C# Questions - Stack Overflow",
                Domain = "stackoverflow.com",
                Description = "Find answers to C# programming questions on Stack Overflow",
                Content = "Stack Overflow is a community-driven Q&A platform for programmers. Get help with C# coding problems, best practices, and troubleshooting.",
                Keywords = new List<string> { "csharp", "questions", "community", "help" },
                IndexedAt = DateTime.UtcNow.AddHours(-3),
                LastModified = DateTime.UtcNow.AddHours(-1),
                Language = "en"
            }
        };

        foreach (var doc in sampleDocuments)
        {
            _documents[doc.Id] = doc;
        }
    }
}
