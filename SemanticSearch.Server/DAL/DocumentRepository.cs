using Elasticsearch.Net;
using Microsoft.AspNetCore.Http.HttpResults;
using Nest;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly IElasticClient _elasticClient;
        private readonly ILogger<DocumentController> _logger;
        private readonly string? indexName = "document";

        public DocumentRepository(IElasticClient elasticClient, ILogger<DocumentController> logger)
        {
            _elasticClient = elasticClient;
            _logger = logger;
        }
        public async Task<ISearchResponse<Document>?> Search(string searchString)
        {
			try
			{
                if (string.IsNullOrEmpty(searchString))
                {
                    // TODO: Add handling of an empty searchString
                }
                return await _elasticClient.SearchAsync<Document>(
                    s => s.Index(indexName).Query(
                        q => q.QueryString(
                            d => d.Query('*' + searchString + '*')
                            )
                        ).Size(10)
                    );
			}
			catch (Exception e)
			{
                _logger.LogError("[DocumentRepository] Search() failed when SearchAsync() was called. Error message:{Message}", e.Message);
                return null;
            }
        }

        public async Task<IndexResponse> Add(Document document)
        {
            return await _elasticClient.IndexAsync(document, i => i.Index(indexName).OpType(OpType.Index));
        }
    }
}
