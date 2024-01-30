using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface IDocumentRepository
    {
        Task<ISearchResponse<Document>?> Search(string searchString);
        Task<IndexResponse> Add(Document document);
    }
}
