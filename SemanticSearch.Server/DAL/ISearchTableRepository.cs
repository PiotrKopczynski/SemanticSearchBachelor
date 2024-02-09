using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface ISearchTableRepository
    {
        Task<ISearchResponse<SearchTable>?> Search(string searchString);
        Task<IndexResponse> AddSearchTable(SearchTable searchTable);
    }
}
