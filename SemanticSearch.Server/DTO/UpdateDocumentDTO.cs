using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DTO
{
    /// <summary>
    /// A class defining the Data Transfer Object received from the frontend for updating a document
    /// </summary>
    public class UpdateDocumentDTO
    {
        public required DocumentProperties PreviousDocumentProperties {  get; set; }
        public List<ChildEdge>? ChildEdges { get; set; }
        public List<ParentEdge>? ParentEdges { get; set; }
    }
}
