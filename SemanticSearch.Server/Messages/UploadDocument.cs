using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command to initiate the UploadDocumentPolicy Saga
    /// </summary>
    public class UploadDocument : ICommand
    {
        public required string DocumentId { get; set; }
        public required string DocumentText { get; set; }
        public required string DocumentInitialText { get; set; }
        public required DocumentProperties DocumentProperties { get; set; }
        public List<ChildEdge>? ChildEdges { get; set; }
        public List<ParentEdge>? ParentEdges { get; set; }
        public required bool IsUpdate { get; set; }
    }
}
