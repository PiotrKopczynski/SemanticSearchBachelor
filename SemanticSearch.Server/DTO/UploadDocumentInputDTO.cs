
namespace SemanticSearch.Server.DTO
{
    public class UploadDocumentInputDTO
    {
        public required Dictionary<string, object?> DocumentProperties {  get; set; }
        public List<Dictionary<string, string>>? DocumentEdges { get; set; }
    }
}
