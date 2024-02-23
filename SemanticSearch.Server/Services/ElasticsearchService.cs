using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public static class ElasticsearchService
    {
        public static async Task AddElasticSearch(this IServiceCollection services, IConfiguration configuration, ILogger logger)
        {
            var url = configuration["ELKConfiguration:Uri"] ?? "";

            var searchTableIndex = configuration["ELKConfiguration:searchTableIndex"] ?? "";
            logger.LogInformation("This is from Elasticsearch");
            var elasticSettings = new ConnectionSettings(new Uri(url));
            //AddDefaultMappings(elasticSettings);
            var client = new ElasticClient(elasticSettings);
            services.AddSingleton<IElasticClient>(client); // A singleton is shared across all services and dependencies during application lifetime.

            await CreateIndex(client, searchTableIndex, logger);
        }

        private static void AddDefaultMappings(ConnectionSettings settings) // Add index rules here
        {
            /*settings.DefaultMappingFor<SearchTable>(d => d
                .Ignore(x => x.idOfNewer)); // Ignore these attribuses when querying*/
        }

        private static async Task CreateIndex(IElasticClient client, string indexName, ILogger logger)
        {
            try
            {
                var response = await client.Indices.ExistsAsync(indexName);

                if (response.Exists)
                {
                    await client.Indices.DeleteAsync(indexName); // Delete if the index exists
                }
                var result = await client.Indices.CreateAsync(indexName, i => i.Map<SearchTable>(x => x.AutoMap()));
                if (result.ServerError != null)
                {
                    logger.LogError("[ElasticsearchService] Index creation failed for indexName: {indexName}, Error message:{Message}", indexName, result.ServerError.ToString());
                    throw new InvalidOperationException(result.ServerError.ToString());
                }
            }
            catch (Exception e)
            {
                logger.LogError("[ElasticsearchService] Index creation failed for indexName: {indexName}, Error message:{Message}", indexName, e.Message);
                throw new InvalidOperationException("Failed to create Elasticsearch index with an exception.", e);
            }
        }
    }
}
