using Gremlin.Net.Driver;
using Gremlin.Net.Structure;
using Gremlin.Net.Structure.IO.GraphSON;
using SemanticSearch.Server.CustomExceptions;

namespace SemanticSearch.Server.Services
{
    public class GremlinService : IGremlinService
    {
        private readonly GremlinClient _gremlinClient;
        private readonly ILogger<GremlinService> _logger;

        /// <summary>
        /// Service used for communicating with the Azure Cosmos Gremlin database.
        /// Method documentation is found in the Interface.
        /// </summary>
        public GremlinService(IConfiguration configuration,
            ILogger<GremlinService> logger)
        {
            _logger = logger;
            string? hostName = configuration["GremlinConfiguration:HostName"];
            int port = 443;
            string? key = configuration["GremlinConfiguration:GremlinKey"];
            string? databaseName = configuration["GremlinConfiguration:DatabaseName"];
            string? graphName = configuration["GremlinConfiguration:GraphName"];
            
            if (string.IsNullOrEmpty(hostName) || 
                string.IsNullOrEmpty(databaseName) || 
                string.IsNullOrEmpty(graphName) || 
                string.IsNullOrEmpty(key))
            {
                _logger.LogError("[GremlinService] Gremlin configuration parameters are missing or invalid.");
                throw new ArgumentException("[GremlinService] Gremlin configuration parameters are missing or invalid.");
            }
            try
            {
                var gremlinServer = new GremlinServer(hostName, port, enableSsl: true, 
                    username: "/dbs/" + databaseName + "/colls/" + graphName, password: key);

                _gremlinClient = new GremlinClient(gremlinServer,
                messageSerializer: new GraphSON2MessageSerializer());
            }
            catch (ArgumentNullException e)
            {
                _logger.LogError("[GremlinService] Failed to create a gremlinClient: {ErrorMessage}", e.Message);
                throw;
            }
            catch (ArgumentException e)
            {
                _logger.LogError("[GremlinService] Invalid configuration: {ErrorMessage}", e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[GremlinService] Failed to create a gremlinClient.");
                throw new InvalidOperationException("Failed to create the Gremlin client.", e);
            }
        }

        public async Task<ResultSet<dynamic>?>ExecuteGremlinQueryAsync(string query)
        {
            // The Submit Async method will throw a ResponseException if there is an error
            var result = await _gremlinClient.SubmitAsync<dynamic>(query) ??
                    throw new InvalidOperationException("The gremlin query result is unexpectedly null");
            if (result.StatusAttributes.ContainsKey("x-ms-status-code"))
            {
                // Check the status code for errors
                var statusCodeString = result.StatusAttributes["x-ms-status-code"]?.ToString();
                if (statusCodeString != null && int.TryParse(statusCodeString, out var statusCode) && statusCode >= 400)
                {
                    throw new GremlinQueryExecutionException($"Gremlin query execution failed with status code: {statusCode}");
                }
            }
            return result;
        }
    }
}
