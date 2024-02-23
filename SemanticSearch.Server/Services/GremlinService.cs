using Gremlin.Net.Driver;
using Gremlin.Net.Structure;
using Gremlin.Net.Structure.IO.GraphSON;

namespace SemanticSearch.Server.Services
{
    public class GremlinService : IGremlinService
    {
        private readonly GremlinClient _gremlinClient;
        private readonly ILogger<GremlinService> _logger;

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

        public async Task<ResultSet<Dictionary<string, object>>?>ExecuteGremlinQureyAsync(string query)
        {
            try
            {
                // The Submit Async method will throw a ResponseException if there is an error
                return await _gremlinClient.SubmitAsync<Dictionary<string, object>>(query);
            }
            catch (Exception e)
            {
                _logger.LogError("[GremlinService] The query failed and the SubmitAsync function returned an exception: {Message}", e.Message);
                return null;
            }
        }
    }
}
