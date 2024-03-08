using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface ISearchTableRepository
    {
        Task<ISearchResponse<SearchTable>?> Search(string searchString, List<string> idList, int? pageNumber, int? pageSize);
        Task AddSearchTable(SearchTable searchTable);
        Task<DeleteResponse> DeleteSearchTable(string id);
        Task<UpdateResponse<SearchTable>> UpdateSearchTable(string id, string propertyName, object newValue);
    }
}
