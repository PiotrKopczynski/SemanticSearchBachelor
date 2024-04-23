using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DTO
{
    /// <summary>
    /// A class defining the Data Transfer Object received from the fronend that specifies filters .
    /// </summary>
    public class SearchDTO
    {
        // The ids and labels of the vertices that the document is supposed to have a direct or indirect connection to.
        public List<VertexIdentificator>? RelatedVertices { get; set; }
        // The below dates need to be of a specific format. Example: 2024-03-23T00:38:15Z
        public string? FromDate { get; set; }
        public string? ToDate { get; set; }
        // Dictionary of property names and values that the document is supposed to have.
        public Dictionary<string, object?>? DocumentPropertyFilters { get; set; }
        // List containing the ids of tag vertices that the document is supposed to have an edge to.
        public List<string>? TagIds { get; set; }

        public bool IsEmpty()
        {
            return (RelatedVertices == null || RelatedVertices.Count == 0) && string.IsNullOrEmpty(FromDate) && string.IsNullOrEmpty(ToDate) && (DocumentPropertyFilters == null || DocumentPropertyFilters.Count == 0) && (TagIds == null || TagIds.Count == 0);
        }
    }
}
