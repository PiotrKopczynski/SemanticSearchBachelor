using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command for uploading a document to Gremlin
    /// </summary>
    public class UploadToGremlin : ICommand
    {
        public required string DocumentId { get; set; }
        public required DocumentProperties DocumentProperties { get; set; }
        public List<ChildEdge>? ChildEdges { get; set; }
        public List<ParentEdge>? ParentEdges { get; set; }
    }
}
