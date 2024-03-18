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
        /// Method documentation is found in the interface.
        /// </summary>
        public GremlinService(IConfiguration configuration,
            ILogger<GremlinService> logger)
        {
            _logger = logger;
            string? hostName = configuration["GremlinConfiguration:HostName"] ??
                throw new ApplicationConfigurationException("GremlinConfiguration:HostName was null when retrieved from the configuration.");
            int port = 443;
            string? key = configuration["GremlinConfiguration:GremlinKey"] ??
                throw new ApplicationConfigurationException("GremlinConfiguration:GremlinKey was null when retrieved from the configuration.");
            string? databaseName = configuration["GremlinConfiguration:DatabaseName"] ??
                throw new ApplicationConfigurationException("GremlinConfiguration:DatabaseName was null when retrieved from the configuration.");
            string? graphName = configuration["GremlinConfiguration:GraphName"] ?? 
                throw new ApplicationConfigurationException("GremlinConfiguration:GraphName was null when retrieved from the configuration.");
            
            try
            {
                var gremlinServer = new GremlinServer(hostName, port, enableSsl: true, 
                    username: "/dbs/" + databaseName + "/colls/" + graphName, password: key);

                _gremlinClient = new GremlinClient(gremlinServer,
                messageSerializer: new GraphSON2MessageSerializer());
            }
            catch (Exception e)
            {
                throw new GremlinServiceException("Failed to create the Gremlin client.", e);
            }
        }

        public async Task<ResultSet<dynamic>?>ExecuteGremlinQueryAsync(string query)
        {
            // The Submit Async method will throw a ResponseException if there is an error
            var result = await _gremlinClient.SubmitAsync<dynamic>(query) ??
                    throw new GremlinQueryExecutionException($"The gremlin query result is unexpectedly null for the query:{query}");
            if (result.StatusAttributes.ContainsKey("x-ms-status-code"))
            {
                // Check the status code for errors
                var statusCodeString = result.StatusAttributes["x-ms-status-code"]?.ToString();
                if (statusCodeString != null && int.TryParse(statusCodeString, out var statusCode) && statusCode >= 400)
                {
                    throw new GremlinQueryExecutionException($"Gremlin query execution failed with status code: {statusCode} for the query:{query}");
                }
            }
            return result;
        }
    }
}
