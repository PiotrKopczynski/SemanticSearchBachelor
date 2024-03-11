using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Services
{
    public interface IGremlinService
    {
        /// <summary>
        /// Method for executing a gremlin query.
        /// </summary>
        /// <returns>
        /// A ResultSet containing the query results or information about the query execution.
        /// </returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task<ResultSet<dynamic>?> ExecuteGremlinQueryAsync(string query);
    }
}
