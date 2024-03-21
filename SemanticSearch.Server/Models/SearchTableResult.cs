namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class contianing the information that is returned by an elasticsearch search.
    /// </summary>
    public class SearchTableResult
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string InitialText { get; set; } = string.Empty; // The first x characters of the original text
        // that is displayed as part of the search results.
    }
}
