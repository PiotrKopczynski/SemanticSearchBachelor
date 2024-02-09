using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public static class ElasticsearchService
    {
        public static async Task AddElasticSearch(this IServiceCollection services, IConfiguration configuration)
        {
            var url = configuration["ELKConfiguration:Uri"] ?? "";

            var searchTableIndex = configuration["ELKConfiguration:searchTableIndex"] ?? "";

            var elasticSettings = new ConnectionSettings(new Uri(url));
            //AddDefaultMappings(elasticSettings);
            var client = new ElasticClient(elasticSettings);
            services.AddSingleton<IElasticClient>(client); // A singleton is shared across all services and dependencies during application lifetime.

            await CreateIndex<SearchTable>(client, searchTableIndex);
        }

        private static void AddDefaultMappings(ConnectionSettings settings) // Add index rules here
        {
            /*settings.DefaultMappingFor<SearchTable>(d => d
                .Ignore(x => x.idOfNewer)); // Ignore these attribuses when querying*/
        }

        private static async Task CreateIndex<T>(IElasticClient client, string indexName) where T : class // where T : class ensures that T is a reference type(a class)
        {
            var response = await client.Indices.ExistsAsync(indexName);

            if (response.Exists)
            {
                await client.Indices.DeleteAsync(indexName); // Delete if the index exists
            }
            await client.Indices.CreateAsync(indexName, i => i.Map<T>(x => x.AutoMap()));
        }
    }
}
