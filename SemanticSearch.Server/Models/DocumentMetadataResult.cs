using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class representing the data returned by the GetDocumentMetadata endpoint.
    /// </summary>
    public class DocumentMetadataResult
    {
        public Dictionary<string, object> DocumentProperties { get; set; } = [];
        public ResultSet<dynamic>? DocumentRelations { get; set; }
    }
}
