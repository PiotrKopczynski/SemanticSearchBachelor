using Gremlin.Net.Structure.IO.GraphBinary.Types;

namespace SemanticSearch.Server.Models
{
    public class DocumentProperties
    {
        public required bool IsTextDocument { get; set; }
        public required string Uuid { get; set; }
        public required string Title { get; set; }
        public required int VersionId { get; set; }
        public required string? PreviousVersionId { get; set; }
        public required string? NextVersionId { get; set; }
        public required bool IsDepreciated { get; set; }
        public required DateTime? DepreciationDate { get; set; }
    }
}
