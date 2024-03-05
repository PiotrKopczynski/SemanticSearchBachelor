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
        public async Task<PaginatedSearchResults> Search(string searchString, List<string> idList, object[]? searchAfterValues = null)
        {
            try
            {
                var response = await _elasticClient.SearchAsync<SearchTable>(s => s
                    .Index(_indexName)
                    .Query(q => q
                        .Bool(b => b
                            //First apply a filter based on a list of Id's only if the list is not null and not empty
                            .Filter(f => idList != null && idList.Any() ? f.Ids(i => i.Values(idList)) : null)
                            .Must(m => m
                                .QueryString(qs => qs
                                    .Fields(f => f
                                        // Boost the relevance of a match in the Title field
                                        .Field(f => f.Title, boost: 10)
                                        .Field(f => f.Text))
                                    // If the searchString is empty it will be handled
                                    .Query($"*{searchString}*")))))
                    // Sort the results based on the text-search relevance.
                    .Sort(ss => ss
                        .Field(f => f
                            .Field("_score")
                            .Order(SortOrder.Descending)))
                    // Add pagination based on a list of values that represents the sort values of the last hit on the previous page.
                    .SearchAfter(searchAfterValues)
                    // Limit the number of returned results.
                    .Size(10));

                // Initialize the searchAfterValues and perform checks to avoid exceptions
                object[]? searchAfterValuesTemp = null;
                if (response.Hits.Any() && response.Hits.Last().Sorts != null)
                {
                    searchAfterValuesTemp = response.Hits.Last().Sorts.ToArray();
                }

                return new PaginatedSearchResults
                {
                    Results = response,
                    SearchAfterValues = searchAfterValuesTemp
                };
            }
            catch (ElasticsearchClientException e)
            {
                _logger.LogError("[SearchTableRepository] Elasticsearch client error in Search for the searchString: {searchString}. Error message: {Message}", searchString, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[DocumentRepository] Search() failed when SearchAsync() was called. Error message:{Message}", e.Message);
                return null;
            }
        }

        public async Task AddSearchTable(SearchTable searchTable)
        {
            try
            {
                var result =  await _elasticClient.IndexAsync(searchTable, i => i
                .Index(_indexName)
                // Use OpType.Index to overwrite if a document with that Id already exists. Use OpType.create to give an error when trying to index a document with an existing Id.
                .OpType(OpType.Index));

                if (!result.IsValid)
                {
                    _logger.LogError("[SearchTableRepository] Elasticsearch failed to add the document with the title: {title}. Error message: {ServerError}", searchTable.Title, result.ServerError);
                    throw new InvalidOperationException($"Elasticsearch failed to create a document: {result.ServerError}");
                }
            }
            catch (InvalidOperationException)
            {
                // The exception has already been logged.
                throw;
            }
            catch (ElasticsearchClientException e)
            {
                _logger.LogError("[SearchTableRepository] Elasticsearch client error in AddSearchTable for the searchTable with the title: {title}. Error message: {Message}", searchTable.Title, e.Message);
                throw;
            }
            catch (ArgumentException e)
            {
                _logger.LogError("[SearchTableRepository] Invalid searchTable (with the title:{title}) provided to AddSearchTable. Error message: {Message}", searchTable.Title, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[ElasticsearchService] AddSearchTable failed with an unexpected exception for the searchTable with the title: {title}. Error message:{Message}", searchTable.Title, e.Message);
                throw;
            }            
        }

        public async Task<DeleteResponse> DeleteSearchTable(string id)
        {
            try
            {
                // In the future can change from the strongly-typed function if we want to store different objects in Elasticsearch.
                var result = await _elasticClient.DeleteAsync<SearchTable>(id);
                if (!result.IsValid)
                {
                    _logger.LogError("[SearchTableRepository] Elasticsearch failed to delete the document with id: {id}. Error message: {ServerError}", id, result.ServerError);
                    throw new InvalidOperationException($"Elasticsearch failed to delete a document: {result.ServerError}");
                }

                return result;
            }
            catch (InvalidOperationException)
            {
                // The exception has already been logged.
                throw;
            }
            catch (ElasticsearchClientException e)
            {
                _logger.LogError("[SearchTableRepository] Elasticsearch client error in DeleteSearchTable when trying" +
                    " to delete a document with the id: {id}. Error message: {Message}", id, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[ElasticsearchService] DeleteSearchTable failed with an unexpected exception for the id: {id}. Error message:{Message}", id, e.Message);
                throw;
            }
        }

        public async Task<UpdateResponse<SearchTable>> UpdateSearchTable(string id, SearchTable updatedSearchTable)
        {
            try
            {
                var result = await _elasticClient.UpdateAsync<SearchTable>(id, u => u
                .Index(_indexName)
                .Doc(updatedSearchTable));
                if (!result.IsValid)
                {
                    _logger.LogError("[SearchTableRepository] Elasticsearch failed to update the document with id: {id}. Error message: {ServerError}", id, result.ServerError);
                    throw new InvalidOperationException($"Elasticsearch failed to update a document: {result.ServerError}");
                }
                return result;
            }
            catch (InvalidOperationException)
            {
                // The exception has already been logged.
                throw;
            }
            catch (ElasticsearchClientException e)
            {
                _logger.LogError("[SearchTableRepository] Elasticsearch client error in UpdateSearchTable when trying" +
                    " to update a document with the id: {id}. Error message: {Message}", id, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[ElasticsearchService] UpdateSearchTable failed with an unexpected exception for the id: {id}. Error message:{Message}", id, e.Message);
                throw;
            }    
        }
    }
}
