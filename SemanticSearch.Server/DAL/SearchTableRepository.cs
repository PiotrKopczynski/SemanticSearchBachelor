using Elasticsearch.Net;
using Microsoft.Extensions.Configuration;
using Nest;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public class SearchTableRepository : ISearchTableRepository
    {
        private readonly IElasticClient _elasticClient;
        private readonly ILogger<SearchTableRepository> _logger;
        private readonly IConfiguration _configuration;

        public SearchTableRepository(IElasticClient elasticClient, 
            ILogger<SearchTableRepository> logger,
            IConfiguration configuration)
        {
            _elasticClient = elasticClient;
            _logger = logger;
            _configuration = configuration;
        }
        public async Task<ISearchResponse<SearchTable>?> Search(string searchString)
        {
            try
            {
                if (string.IsNullOrEmpty(searchString))
                {
                    // TODO: Add handling of an empty searchString
                }
                return await _elasticClient.SearchAsync<SearchTable>(s => s
                    .Index(_configuration["ELKConfiguration:searchTableIndex"])
                    .Query(q => q
                        .QueryString(qs => qs // Allows for wildcard searching, meaning that partial matches are also returned
                            .Fields(f => f // Choose which attributes to perform the query on
                                .Field(f => f.Title, boost: 10) // Boost the score of the Title attribute such that matches are more relevant
                                .Field(f => f.Text))
                            .Query($"*{searchString}*")
                ))
                    .Size(10)
                    );
            }
            catch (Exception e)
            {
                _logger.LogError("[DocumentRepository] Search() failed when SearchAsync() was called. Error message:{Message}", e.Message);
                return null;
            }
        }

        public async Task<IndexResponse> AddSearchTable(SearchTable searchTable)
        {
            // TODO: add code for creating a searchTable object from the document.
            return await _elasticClient.IndexAsync(searchTable, i => i
            .Index(_configuration["ELKConfiguration:searchTableIndex"])
            .OpType(OpType.Index));
            /*
             * Getting the Id of the newly indexed document: indexResponse.Id;
             * 
             * Setting the Id of a document about to be indexed:
             * var indexResponse = await _elasticClient.IndexDocumentAsync(document, idx => idx
                    .Index("your_index_name")  // specify your index name
                    .Id("your_desired_id")
             */
        }
    }
}
