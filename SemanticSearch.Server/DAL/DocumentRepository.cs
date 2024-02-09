using Elasticsearch.Net;
using iText.Kernel.Pdf;
using Microsoft.AspNetCore.Http.HttpResults;
using Nest;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly IElasticClient _elasticClient;
        private readonly IAzureStorageService _azureStorageService;
        private readonly ILogger<DocumentController> _logger;

        public DocumentRepository(IElasticClient elasticClient,
            IAzureStorageService azureStorageService,
            ILogger<DocumentController> logger)
        {
            _elasticClient = elasticClient;
            _azureStorageService = azureStorageService;
            _logger = logger;
        }

        public Task<bool> DeleteDocument(string id)
        {
            // TODO: Add logic that deletes the pdf from the blob storage and the corresponding
            // searchtable from the elasticsearch index.
            throw new NotImplementedException();
        }

        public Task<PdfDocument> GetDocument(string id, bool getPreviousVersions)
        {
            // TODO: Add logic for getting a document(eventually also its previous versions), and by it's id.
            throw new NotImplementedException();
        }

        public Task<IndexResponse> UploadDocument(PdfDocument document)
        {
            // TODO: Add logic for getting the text from the pdf, filter it and then upload the
            // document into the blob storage and the searchtable into the elasticsearch index.
            throw new NotImplementedException();
        }
    }
}