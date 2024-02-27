
namespace SemanticSearch.Server.DTO
{
    public class UploadDocumentInputDTO
    {
        public required Dictionary<string, object> documentProperties {  get; set; }
        public List<Dictionary<string, string>>? documentEdges { get; set; }
    }
}
