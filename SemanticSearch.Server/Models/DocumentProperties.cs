using Gremlin.Net.Structure.IO.GraphBinary.Types;

namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Class representing the stored metadata of a document in the graph database.
    /// </summary>
    [Serializable]
    public class DocumentProperties : EntityProperties
    {
        public required bool IsTextDocument { get; set; }
        public required string Title { get; set; }
        public required string LastUpdatedTimestamp { get; set; }
        public required string CreationTimestamp { get; set; }
        // Properties used for version control:
        public required int VersionId { get; set; } // An int that will increment by one for each update
        public required string? PreviousVersionId { get; set; }
        public required string? NextVersionId { get; set; }
        public required bool IsDepreciated { get; set; }
        public required string? DepreciationDate { get; set; }
        
    }
}
