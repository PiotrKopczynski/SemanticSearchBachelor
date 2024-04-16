using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class representing the data returned by the SearchDocuments endpoint.
    /// </summary>
    public class SearchDocumentsResult
    {
        public required List<SearchTableResult>? DocumentList { get; set; }
        public required long SearchResultCount { get; set; }
    }
}
