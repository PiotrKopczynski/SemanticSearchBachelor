namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class contianing the information that is returned by an elasticsearch search.
    /// Here the attribute names start with small letters. This is to fit the structure of the StringResult object
    /// that we get from a semantic search query against Elasticsearch.
    /// </summary>
    public class SearchTableResult
    {
        public string id { get; set; } = string.Empty;
        public string title { get; set; } = string.Empty;
        public string initialText { get; set; } = string.Empty; // The first x characters of the original text
        // that is displayed as part of the search results.
    }
}
