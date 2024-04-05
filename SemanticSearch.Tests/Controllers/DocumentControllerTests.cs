using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Gremlin.Net.Driver;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NServiceBus;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.ExceptionHandling;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using Xunit;

namespace SemanticSearch.Tests.Controllers
{
    public class DocumentControllerTests
    {
        private readonly Mock<ILogger<DocumentController>> _loggerMock;
        private readonly Mock<IAzureStorageService> _azureStorageServiceMock;
        private readonly Mock<IMetadataRepository> _metadataRepositoryMock; 
        private readonly Mock<IDocumentService> _documentServiceMock;
        private readonly Mock<ISearchTableRepository> _searchTableRepositoryMock;
        private readonly Mock<IMessageSession> _messageSessionMock;
        // Here we use the real IExceptionHandler since it is a utility function used simply to avoid
        // the repetition of code in our endpoints.
        private readonly IExceptionHandler _exceptionHandler;
        private readonly DocumentController _controller;
        // Arrange
        private readonly string exampleId = "exampleId";

        public DocumentControllerTests()
        {
            // Create mock dependencies
            _loggerMock = new Mock<ILogger<DocumentController>>();
            _azureStorageServiceMock = new Mock<IAzureStorageService>();
            _metadataRepositoryMock = new Mock<IMetadataRepository>();
            _documentServiceMock = new Mock<IDocumentService>();
            _searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            _messageSessionMock = new Mock<IMessageSession>();
            // We pass a mocked logger to the ExceptionHandler
            _exceptionHandler = new ExceptionHandler(new Mock<ILogger<ExceptionHandler>>().Object);

            // Create instance of DocumentController with mock dependencies
            _controller = new DocumentController(_loggerMock.Object,
                _azureStorageServiceMock.Object,
                _metadataRepositoryMock.Object,
                _documentServiceMock.Object,
                _searchTableRepositoryMock.Object,
                _messageSessionMock.Object,
                _exceptionHandler);
        }

        [Fact]
        public async Task GetDocumentMetadata_NullorEmptyId_ReturnsBadRequest()
        {
            // Act
            IActionResult nullIdResult = await _controller.GetDocumentMetadata(null);
            IActionResult emptyStringIdResult = await _controller.GetDocumentMetadata("");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyStringIdResult);
        }

        [Fact]
        public async Task GetDocumentMetadata_DocumentPropertiesAreNullForGivenId_ReturnsNotFound()
        {
            // Arrange
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(exampleId, "document")).ReturnsAsync((Dictionary<string, object>?)null);
            // Act
            IActionResult result = await _controller.GetDocumentMetadata(exampleId);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetDocumentMetadata_DocumentPropertiesAreEmptyForGivenId_ReturnsNotFound()
        {
            // Arrange
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(exampleId, "document")).ReturnsAsync(new Dictionary<string, object>());

            // Act
            IActionResult result = await _controller.GetDocumentMetadata(exampleId);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetDocumentMetadata_GetEntityPropertiesThrowsUnexpectedException_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(exampleId, "document")).Throws(new Exception());

            // Act
            IActionResult result = await _controller.GetDocumentMetadata(exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDocumentMetadata_ValidInputAndResult_ReturnsOk()
        {
            // Arrange
            var documentProperties = new Dictionary<string, object> { { "exampleKey", "exampleValue" } };
            var documentRelations = new ResultSet<dynamic>(
                new ReadOnlyCollection<dynamic>([])
                , new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));

            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(exampleId, "document")).ReturnsAsync(documentProperties);
            _metadataRepositoryMock.Setup(repo => repo.GetAdjacentVertexLabelAndId(exampleId, "document")).ReturnsAsync(documentRelations);
            // Act
            IActionResult result = await _controller.GetDocumentMetadata(exampleId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var payload = okResult.Value as DocumentMetadataResult;
            Assert.NotNull(payload);
            if (payload != null)
            {
                Assert.Equal(documentProperties, payload.DocumentProperties);
                Assert.Equal(documentRelations, payload.DocumentRelations);
            }
        }


        /**
        [Fact]
        public async Task SearchDocuments_NullSearchString_ReturnsNotFound()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments(null, null);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task SearchDocuments_EmptySearchString_ReturnsNotFound()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments("", null);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public void SearchDocuments_ParallelExecution()
        {
            // Arrange
            string[] searchStrings = { "apple", "banana", "orange" }; // Add more search strings as needed

            // Act
            var results = new ConcurrentBag<IActionResult>();

            // Execute requests in parallel
            Parallel.ForEach(searchStrings, searchString =>
            {
                var result = _controller.SearchDocuments(searchString, null).Result;
                results.Add(result);
            });

            // Assert
            foreach (var result in results)
            {
                // Add assertions here
                Assert.NotNull(result);
            }
        }
        */
    }
}
