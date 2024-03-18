using Gremlin.Net.Driver;

namespace SemanticSearch.Server.Services
{
    public interface IGremlinService
    {
        /// <summary>
        /// Method for executing a gremlin query.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="IGremlinClient.SubmitAsync"/> method.
        /// </summary>
        /// <returns>
        /// A ResultSet containing the query results or information about the query execution.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> ExecuteGremlinQueryAsync(string query);
    }
}
