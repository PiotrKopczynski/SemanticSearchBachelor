using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface ISearchTableRepository
    {
        Task<PaginatedSearchResults> Search(string searchString, List<string> idList, object[]? afterSearchValues);
        Task AddSearchTable(SearchTable searchTable);
        Task<DeleteResponse> DeleteSearchTable(string id);
        Task<UpdateResponse<SearchTable>> UpdateSearchTable(string id, SearchTable updatedSearchTable);
    }
}
