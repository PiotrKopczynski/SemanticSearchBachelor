namespace SemanticSearch.Server.Services
{
    public interface IDocumentService
    {
        public Task<string> textFromDocument(IFormFile document); 
    }
}
