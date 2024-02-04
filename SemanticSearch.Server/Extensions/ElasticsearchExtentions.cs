using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Extensions
{
    public static class ElasticsearchExtentions
    {
        public static async Task AddElasticSearch(this IServiceCollection services, IConfiguration configuration)
        {
            var url = configuration["ELKConfiguration:Uri"]??"";

            var documentIndex = configuration["ELKConfiguration:documentIndex"] ?? "";
            var imageIndex = configuration["ELKConfiguration:imageIndex"] ?? "";
            var searchTableIndex = configuration["ELKConfiguration:searchTableIndex"] ?? "";

            /*var settings = new ConnectionSettings(new Uri(url))
                .PrettyJson()
                .DefaultIndex(documentIndex);*/
            var elasticSettings = new ConnectionSettings(new Uri(url));
            AddDefaultMappings(elasticSettings);
            var client = new ElasticClient(elasticSettings);
            services.AddSingleton<IElasticClient>(client); // A singleton is shared across all services and dependencies during application lifetime.

            await Task.WhenAll(CreateIndex<Document>(client, documentIndex), 
                CreateIndex<Image>(client, imageIndex), 
                CreateIndex<SearchTable>(client, searchTableIndex)); // This is done such that await tasks dont come one after another resulting in only 1 index being created.
        }

        private static void AddDefaultMappings(ConnectionSettings settings) // Add index rules here
        {
            settings.DefaultMappingFor<Document>(d =>d
                //.Ignore(x => x.commonID)
                .Ignore(x => x.idOfNewer)); // Ignore these attribuses when querying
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
