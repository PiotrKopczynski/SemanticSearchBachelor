
using System.Reflection;

namespace SemanticSearch.Server.DTO
{
    public class UploadDocumentDTO
    {
        public required string Title { get; set; }
        public List<Dictionary<string, string>>? ChildEdges { get; set; }
        public List<Dictionary<string, string>>? ParentEdges { get; set; }
    }
}
