using Elastic.Clients.Elasticsearch;
using Elasticsearch.Net;
using Nest;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public static class ElasticsearchService
    {
        /// <summary>
        /// Method for creating and registering the ElasticClient.
        /// </summary>
        public static async Task AddElasticSearch(this IServiceCollection services, IConfiguration configuration, ILogger logger)
        {
            ElasticClient client;
            string indexName;
            try
            {
                string uri = configuration["ELKConfiguration:Uri"] ?? throw new
                    ApplicationConfigurationException("ELKConfiguration:Uri was null when retrieved from the configuration.");
                string apiKey = configuration["ELKConfiguration:APIKey"] ?? throw new
                    ApplicationConfigurationException("ELKConfiguration:APIKey was null when retrieved from the configuration.");
                string apiId = configuration["ELKConfiguration:APIId"] ?? throw new
                    ApplicationConfigurationException("ELKConfiguration:APIId was null when retrieved from the configuration.");
                indexName = configuration["ELKConfiguration:searchTableIndex"] ??
                    throw new ApplicationConfigurationException("ELKConfiguration:searchTableIndex was null when retrieved from the configuration.");
                var elasticSettings = new ConnectionSettings(new Uri(uri))
                    .ApiKeyAuthentication(apiId, apiKey);
                AddDefaultMappings(elasticSettings, indexName);
                client = new ElasticClient(elasticSettings);
                services.AddSingleton<IElasticClient>(client); // A singleton is shared across all services and dependencies during application lifetime.
            }
            catch (Exception e)
            {
                throw new ElasticSearchServiceException("Failed to create the Elasticsearch client.", e);
            }
            try
            {  
                await CreateIndex(client, indexName, logger);
            }
            catch (Exception e)
            {
                throw new ElasticSearchServiceException("Failed to find and or create an Elasticsearch index.", e);
            }
        }

        /// <summary>
        /// Method that adds default mappings to the Elasticsearch connection settings.
        /// </summary>
        private static void AddDefaultMappings(ConnectionSettings settings, string indexName) // Add defeault index rules here
        {
            settings.DefaultMappingFor<SearchTable>(d => d
                .IndexName(indexName));
                //.Ignore(x => x.Id)); // Ignore these attribuses when querying
        }

        /// <summary>
        /// Method that checks whether the Elasticsearch index exists. If not, it will be created.
        /// </summary>
        private static async Task CreateIndex(IElasticClient client, string indexName, ILogger logger)
        {
            var response = await client.Indices.ExistsAsync(indexName) ?? throw new InvalidOperationException("The elasticsearch response was null.");
            /*if (!response.Exists) // Initialize a basic index if it does not exist
            {
                var result = await client.Indices.CreateAsync(indexName, i => i.Map<SearchTable>(x => x.AutoMap()));
                if (!result.IsValid)
                {
                    logger.LogError("[ElasticsearchService] Index creation failed for indexName: {indexName}, Error message:{ServerError}", indexName, result.ServerError?.ToString());
                    throw new InvalidOperationException(result.ServerError?.ToString());
                }
            }*/
        }
    }
}
