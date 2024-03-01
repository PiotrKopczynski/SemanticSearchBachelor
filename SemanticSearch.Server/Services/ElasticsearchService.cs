using Elasticsearch.Net;
using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public static class ElasticsearchService
    {
        public static async Task AddElasticSearch(this IServiceCollection services, IConfiguration configuration, ILogger logger)
        {
            ElasticClient client;
            try
            {
                string uri = configuration["ELKConfiguration:Uri"] ?? throw new
                    InvalidOperationException("ELKConfiguration:Uri is missing from the configuration.");
                var elasticSettings = new ConnectionSettings(new Uri(uri));
                //AddDefaultMappings(elasticSettings);
                client = new ElasticClient(elasticSettings);
                services.AddSingleton<IElasticClient>(client); // A singleton is shared across all services and dependencies during application lifetime.
            }
            catch (UriFormatException e)
            {
                logger.LogError("[ElasticsearchService] Invalid URI format provided in AddElasticSearch. Error message: {Message}", e.Message);
                throw;
            }
            catch (ElasticsearchClientException e)
            {
                logger.LogError("[ElasticsearchService] Elasticsearch client error in AddElasticClient. Error message: {Message}", e.Message);
                throw;
            }
            catch (InvalidOperationException e)
            {
                // The exception message is informative enough in this case.
                logger.LogError("[ElasticsearchService] InvalidOperationException in AddElasticSearch: Error message: {Message}", e.Message);
                throw;
            }
            catch (Exception e)
            {
                logger.LogError("[ElasticsearchService] AddElasticSearch failed with an unexpected exception. Error message: {Message}", e.Message);
                throw;
            }
            try
            {
                string indexName = configuration["ELKConfiguration:searchTableIndex"] ??
                    throw new InvalidOperationException("ELKConfiguration:searchTableIndex is missing from the configuration.");
                await CreateIndex(client, indexName, logger);
            }
            catch (InvalidOperationException e)
            {
                // The exception message is informative enough in this case.
                logger.LogError("[ElasticsearchService] InvalidOperationException in AddElasticSearch: Error message: {Message}", e.Message);
                throw;
            }
            catch (Exception e)
            {
                logger.LogError("[ElasticsearchService] CreateIndex threw an exception in AddElasticSearch. Error message: {Message}", e.Message);
                throw;
            }
        }

        /*private static void AddDefaultMappings(ConnectionSettings settings) // Add defeault index rules here
        {
            settings.DefaultMappingFor<SearchTable>(d => d
                .Ignore(x => x.Id)); // Ignore these attribuses when querying
        }*/

        private static async Task CreateIndex(IElasticClient client, string indexName, ILogger logger)
        {
            try
            {
                var response = await client.Indices.ExistsAsync(indexName);

                /*if (response.Exists)
                {
                    await client.Indices.DeleteAsync(indexName); // Delete if the index exists
                }*/
                if (!response.Exists)
                {
                    var result = await client.Indices.CreateAsync(indexName, i => i.Map<SearchTable>(x => x.AutoMap()));
                    if (result.ServerError != null)
                    {
                        logger.LogError("[ElasticsearchService] Index creation failed for indexName: {indexName}, Error message:{Message}", indexName, result.ServerError.ToString());
                        throw new InvalidOperationException(result.ServerError.ToString());
                    }
                }
            }
            catch (ElasticsearchClientException e)
            {
                logger.LogError("[ElasticsearchService] Elasticsearch client error in CreateIndex. Error message: {Message}", e.Message);
                throw;
            }
            catch (ArgumentException e)
            {
                logger.LogError("[ElasticsearchService] Invalid argument provided to CreateIndex for indexName: {indexName}" +
                    "Error message: {Message}", indexName, e.Message);
                throw;
            }
            catch (InvalidOperationException e)
            {
                // The exception message is informative enough in this case.
                logger.LogError("[ElasticsearchService] InvalidOperationException in CreateIndex: Error message: {Message}", e.Message);
                throw;
            }
            catch (Exception e)
            {
                logger.LogError("[ElasticsearchService] CreateIndex failed for indexName: {indexName} with an unexpected exception. Error message:{Message}", indexName, e.Message);
                throw;
            }
        }
    }
}
