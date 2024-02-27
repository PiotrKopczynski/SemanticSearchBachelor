using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Services
{
    public interface IGremlinService
    {
        // Method that executes a query
        Task<ResultSet<dynamic>?> ExecuteGremlinQueryAsync(string query);
    }
}
