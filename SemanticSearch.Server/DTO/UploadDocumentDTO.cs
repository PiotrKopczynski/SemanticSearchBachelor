
using SemanticSearch.Server.Models;
using System.Reflection;

namespace SemanticSearch.Server.DTO
{
    /// <summary>
    /// A class defining the Data Transfer Object received from the frontend for document upload.
    /// </summary>
    public class UploadDocumentDTO
    {
        public required string Title { get; set; }
        public List<ChildEdge>? ChildEdges { get; set; }
        public List<ParentEdge>? ParentEdges { get; set; }
    }
}
