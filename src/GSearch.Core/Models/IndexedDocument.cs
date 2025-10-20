namespace GSearch.Core.Models;

/// <summary>
/// Represents an indexed document in the search index
/// </summary>
public class IndexedDocument
{
    /// <summary>
    /// Unique identifier for the document
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// The URL of the document
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// The title of the document
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The full text content of the document
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// The domain this document belongs to
    /// </summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>
    /// Meta description or summary
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// When this document was indexed
    /// </summary>
    public DateTime IndexedAt { get; set; }

    /// <summary>
    /// When this document was last modified
    /// </summary>
    public DateTime? LastModified { get; set; }

    /// <summary>
    /// List of keywords associated with this document
    /// </summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>
    /// Language of the document content (ISO 639-1 code)
    /// </summary>
    public string Language { get; set; } = "en";
}
