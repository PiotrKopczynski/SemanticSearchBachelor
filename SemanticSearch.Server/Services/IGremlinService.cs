using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Services
{
    public interface IGremlinService
    {
        // Method that executes a query
        Task<ResultSet<Dictionary<string, object>>?> ExecuteGremlinQureyAsync(string query);
    }
}
