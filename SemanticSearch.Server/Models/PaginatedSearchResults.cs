using Nest;

namespace SemanticSearch.Server.Models
{
    public class PaginatedSearchResults
    {
        public required ISearchResponse<SearchTable> Results { get; set; }
        // Variable used for pagination that is a List of values that represents the sort values
        // of the last hit on the previous page.
        public object[]? SearchAfterValues { get; set; }
    }
}
