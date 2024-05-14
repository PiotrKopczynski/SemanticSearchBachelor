using Elasticsearch.Net;
using Nest;
using SemanticSearch.Server.Models;
using OpType = Elasticsearch.Net.OpType;

namespace SemanticSearch.Server.DAL
{
    public class SearchTableRepository : ISearchTableRepository
    {
        private readonly IElasticClient _elasticClient;
        private readonly ILogger<SearchTableRepository> _logger;
        private readonly string _indexName;

        public SearchTableRepository(IElasticClient elasticClient, 
            ILogger<SearchTableRepository> logger,
            IConfiguration configuration)
        {
            _elasticClient = elasticClient;
            _logger = logger;
            _indexName = configuration["ELKConfiguration:searchTableIndex"] ?? throw new InvalidOperationException("ELKConfiguration:searchTableIndex is missing from the configuration."); ;        
        }

        public async Task<ISearchResponse<SearchTableResult>?> Search(string? searchString, List<string> idList, int? pageNumber, int? pageSize)
        {
            // A number describing which page of results to display
            pageNumber ??= 1;
            // The amout of results to return each page
            pageSize ??= 10;
            return await _elasticClient.SearchAsync<SearchTableResult>(s => s
                    .Index(_indexName)
                    .Query(q => q
                        .Bool(b => b
                            //First apply a filter based on a list of Id's only if the list is not null and not empty
                            .Filter(f => idList != null && idList.Count != 0 ? f.Ids(i => i.Values(idList)) : null)
                            .Should(sh => sh
                                .Bool(ib => ib
                                    .Should(ish => ish
                                        .MatchPhrase(mp => mp
                                            .Field(f => f.Title)
                                            .Query(searchString)
                                            .Boost(10)), // Boost exact matches in Title
                                        ish => ish.MatchPhrase(mp => mp
                                            .Field("text")
                                            .Query(searchString)
                                            .Boost(1)), // Boost exact matches in text
                                        ish => ish.MatchPhrase(mp => mp
                                            .Field(f => f.InitialText)
                                            .Query(searchString)
                                            .Boost(5))) // Boost exact matches in the initial text
                                    .MinimumShouldMatch(1)), // At least one of the 'should' clauses must match
                                sh => sh.QueryString(qs => qs // Partial matches
                                    .Fields(f => f
                                        .Field(f => f.Title, boost: 10) // Make matches in the title more important
                                        .Field("text"))
                                    .Query($"*{searchString}*"))))) // No MinimumShouldMatch parameter here
                                                                    // Return the results after the value inside of the from clause.
                    .From((pageNumber - 1) * pageSize)
                    // Limit the number of returned results.
                    .Size(pageSize));
        }

        public async Task<IndexResponse> AddSearchTable(SearchTable searchTable)
        {
            return await _elasticClient.IndexAsync(searchTable, i => i
                .Index(_indexName)
                // Use OpType.Index to overwrite if a document with that Id already exists. Use OpType.create to give an error when trying to index a document with an existing Id.
                .OpType(OpType.Index));   
        }

        public async Task<DeleteResponse> DeleteSearchTable(string id)
        {
            // In the future can change from the strongly-typed function if we want to store different objects in Elasticsearch.
            return await _elasticClient.DeleteAsync<SearchTable>(id);
        }

        public async Task<UpdateResponse<SearchTable>> UpdateSearchTable(string id, string propertyName, object newValue)
        {
            return await _elasticClient.UpdateAsync<SearchTable>(id, u => u
                .Index(_indexName)
                .Script(s => s
                .Source($"ctx._source.{propertyName} = params.value")
                .Params(p => p
                    .Add("value", newValue))));
        }
    }
}
