#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.

using System.Collections.ObjectModel;
using System.Security.Claims;
using Azure;
using Gremlin.Net.Driver;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Nest;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.ExceptionHandling;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Tests.Controllers
{
    public class DocumentControllerTests
    {
        private readonly Mock<ILogger<DocumentController>> _loggerMock;
        private readonly Mock<IBlobStorageRepository> _blobStorageRepositoryMock;
        private readonly Mock<IMetadataRepository> _metadataRepositoryMock; 
        private readonly Mock<IDocumentService> _documentServiceMock;
        private readonly Mock<ISearchTableRepository> _searchTableRepositoryMock;
        private readonly Mock<IMessageSession> _messageSessionMock;
        private readonly Mock<IFormFile> _documentFileMock;
        // Here we use the real IExceptionHandler since it is a utility function used simply to avoid
        // the repetition of code in our endpoints.
        private readonly IExceptionHandler _exceptionHandler;
        private readonly IUserPermissionsService _userPermissionsService;
        private readonly DocumentController _controller;
        // Arrange
        private readonly string _exampleId = "exampleId";
        private DocumentProperties _documentProperties = new()
        {
            CreationDate = "12-01",
            CreationTimestamp = "2022-12-01T22:53:45Z",
            DepreciationDate = "",
            Id = "example",
            IsDepreciated = false,
            IsTextDocument = true,
            NextVersionId = "",
            PreviousVersionId = "1234567",
            Title = "Test",
            Version = 1,
            VersionId = "example",
            OwnerId = "examlpe",
            OwnerEmail = "example",
            OwnerName = "example example"
        };
        private readonly Dictionary<string, object> _documentMetaProperties = new() { { "exampleKey", "exampleValue" } };
        private readonly ResultSet<dynamic> _documentMetaRelations = new(
            new ReadOnlyCollection<dynamic>([]), 
            new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));
        private readonly ResultSet<dynamic> _gremlinUserPermissionsResult = new(
                new ReadOnlyCollection<dynamic>(["all"]),
                new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));

        public DocumentControllerTests()
        {
            // Create mock dependencies
            _loggerMock = new Mock<ILogger<DocumentController>>();
            _blobStorageRepositoryMock = new Mock<IBlobStorageRepository>();
            _metadataRepositoryMock = new Mock<IMetadataRepository>();
            _documentServiceMock = new Mock<IDocumentService>();
            _searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            _messageSessionMock = new Mock<IMessageSession>();
            _documentFileMock = new Mock<IFormFile>();
            // We pass a mocked logger to the ExceptionHandler
            _exceptionHandler = new ExceptionHandler(new Mock<ILogger<ExceptionHandler>>().Object);
            _userPermissionsService = new UserPermissionsService(_exceptionHandler);

            // Create instance of DocumentController with mock dependencies
            _controller = new DocumentController(_loggerMock.Object,
                _blobStorageRepositoryMock.Object,
                _metadataRepositoryMock.Object,
                _documentServiceMock.Object,
                _searchTableRepositoryMock.Object,
                _messageSessionMock.Object,
                _exceptionHandler,
                _userPermissionsService);
            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim("groups", "groupId"),
                new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", "example"),
                new Claim("preferred_username", "example"),
                new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname", "example"),
                new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname", "example"),
            }));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        private void SetUpValidGetDocument()
        {
            Stream validStream = new MemoryStream([1, 2, 3, 4, 5, 6]);
            string validContentType = "text/plain";
            GetBlobResult validGetBlobResult = new()
            {
                Stream = validStream,
                ContentType = validContentType
            };

            _blobStorageRepositoryMock.Setup(service => service.GetBlob(_exampleId)).ReturnsAsync(validGetBlobResult);
        }

        private void SetUpValidUploadDocument() 
        {
            _blobStorageRepositoryMock.Setup(_ => _.UploadBlob(It.IsAny<string>(), _documentFileMock.Object));
            _documentServiceMock.Setup(_ => _.TextFromDocument(It.IsAny<IFormFile>())).ReturnsAsync(("Example of extracted text", true));
            _documentServiceMock.Setup(_ => _.FilterStopWords(It.IsAny<string>())).Returns("Example extracted text");
        }

        private void SetUpValidGetDocumentMetadata()
        {
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(_exampleId, "document")).ReturnsAsync(_documentMetaProperties);
            _metadataRepositoryMock.Setup(repo => repo.GetAdjacentVertexProperties(_exampleId, "document")).ReturnsAsync(_documentMetaRelations);
        }

        private void SetUpValidDeleteAllDocumentVersions()
        {
            ResultSet<dynamic> documentIds = new(
                new ReadOnlyCollection<dynamic>(["1", "2", "3"]),
                new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));

            _metadataRepositoryMock.Setup(_ => _.GetIdByLabelAndProperty("document", "versionId", _exampleId)).ReturnsAsync(documentIds);
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(It.IsAny<string>())).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));
            _searchTableRepositoryMock.Setup(_ => _.DeleteSearchTable(It.IsAny<string>())).ReturnsAsync(new Nest.DeleteResponse { });
        }

        private void SetUpValidDeleteDocumentVersion()
        {
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel("id", _exampleId, "document")).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties("document", It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties("document", "invalid", It.IsAny<Dictionary<string, object>>())).Throws<Exception>();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(_exampleId)).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(_exampleId, It.IsAny<string>()));
            _searchTableRepositoryMock.Setup(_ => _.DeleteSearchTable(_exampleId)).ReturnsAsync(new Nest.DeleteResponse { });
        }

        private void SetUpValidSearchDocuments()
        {
            ResultSet<dynamic> gremlinResult = new(
                new ReadOnlyCollection<dynamic>(["1", "2", "3"]),
                new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));
            List<SearchTableResult> documents = [new() { id = "1", initialText = "This is a test", title = "Test Document" }];
            Mock<ISearchResponse<SearchTableResult>> elasticResult = new();
            Elasticsearch.Net.StringResponse? validStringResponse = new Elasticsearch.Net.StringResponse("{\"took\":8,\"timed_out\":false,\"_shards\":{\"total\":1,\"successful\":1,\"skipped\":0,\"failed\":0},\"hits\":" +
                "{\"total\":{\"value\":1,\"relation\":\"eq\"},\"max_score\":0.9046474,\"hits\":[{\"_index\":\"semanticsearchtable\",\"_id\":" +
                "\"testId\",\"_score\":0.9046474,\"_source\":{\"_ingest\":{\"processors\":[{\"pipeline\":\"ml.inference.semanticsearch-e5-inference\",\"model_version\":\"12.0.0\",\"types\":[\"pytorch\",\"text_embedding\"],\"" +
                "processed_timestamp\":\"2024-05-19T09:53:11.751960542Z\"}]},\"initialText\":\"test\",\"id\":\"testId\",\"text\":\"test\",\"title\":\"test\"}}]}}");

            elasticResult.Setup(_ => _.IsValid).Returns(true);
            elasticResult.Setup(_ => _.Documents).Returns(documents);
            _searchTableRepositoryMock.Setup(_ => _.Search(It.IsAny<string>(), 
                It.IsAny<List<string>>(),
                It.IsAny<int>(), 
                It.IsAny<int>())).ReturnsAsync(elasticResult.Object);
            _searchTableRepositoryMock.Setup(_ => _.SemanticSearch(It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<int>(),
                It.IsAny<int>())).ReturnsAsync(validStringResponse);
            _metadataRepositoryMock.Setup(_ => _.FilterSearch(
                "document", 
                It.IsAny<List<VertexIdentificator>>(), 
                It.IsAny<string>(), It.IsAny<string>(), 
                It.IsAny<Dictionary<string, object?>>(), 
                It.IsAny<List<string>>())).ReturnsAsync(gremlinResult); 
        }

        private void SetUpValidGenereatePDF()
        {
            Stream streamPDF = new MemoryStream([1, 2, 3, 4, 5, 6]);
            SetUpValidGetDocument();
            _documentServiceMock.Setup(_ => _.GeneratePDF(It.IsAny<Stream>(), It.IsAny<string>())).ReturnsAsync(streamPDF);
        }

        [Fact]
        public async Task GetDocumentMetadata_NullorEmptyId_ReturnsBadRequest()
        {
            // Arrange 
            SetUpValidGetDocumentMetadata();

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
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(_exampleId, "document")).ReturnsAsync((Dictionary<string, object>?)null);
            _metadataRepositoryMock.Setup(repo => repo.GetAdjacentVertexProperties(_exampleId, "document")).ReturnsAsync(_documentMetaRelations);

            // Act
            IActionResult result = await _controller.GetDocumentMetadata(_exampleId);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetDocumentMetadata_DocumentPropertiesAreEmptyForGivenId_ReturnsNotFound()
        {
            // Arrange
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(_exampleId, "document")).ReturnsAsync(new Dictionary<string, object>());
            _metadataRepositoryMock.Setup(repo => repo.GetAdjacentVertexProperties(_exampleId, "document")).ReturnsAsync(_documentMetaRelations);

            // Act
            IActionResult result = await _controller.GetDocumentMetadata(_exampleId);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetDocumentMetadata_GetEntityPropertiesThrowsUnexpectedException_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(repo => repo.GetEntityProperties(_exampleId, "document")).Throws(new Exception());

            // Act
            IActionResult result = await _controller.GetDocumentMetadata(_exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDocumentMetadata_ValidInputAndResult_ReturnsOk()
        {
            // Arrange
            SetUpValidGetDocumentMetadata();
            
            // Act
            IActionResult result = await _controller.GetDocumentMetadata(_exampleId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var payload = okResult.Value as DocumentMetadataResult;
            Assert.NotNull(payload);
            if (payload != null)
            {
                Assert.Equal(_documentMetaProperties, payload.DocumentProperties);
                Assert.Equal(_documentMetaRelations, payload.DocumentRelations);
            }
        }


        [Fact]
        public async Task GetDocumentFile_NullorEmptyId_ReturnsBadRequest()
        {
            // Arrange 
            SetUpValidGetDocument();

            // Act
            IActionResult nullIdResult = await _controller.GetDocumentFile(null);
            IActionResult emptyStringIdResult = await _controller.GetDocumentFile("");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyStringIdResult);
        }

        [Fact]
        public async Task GetDocumentFile_NonExistentBlobId_ReturnsNotFound()
        {
            // Arrange
            // The GetBlob method returns a specific exception if the blob does not exist for the given id.
            _blobStorageRepositoryMock.Setup(service => service.GetBlob(_exampleId)).Throws(new RequestFailedException(404, "Blob not found"));

            // Act
            IActionResult result = await _controller.GetDocumentFile(_exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(404, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDocumentFile_ValidId_ReturnsFile()
        {
            // Arrange
            SetUpValidGetDocument();

            // Act
            IActionResult result = await _controller.GetDocumentFile(_exampleId);

            // Assert
            Assert.IsType<FileStreamResult>(result);
        }

        [Fact]
        public async Task UploadDocument_EmptyDocument_ReturnsBadRequest()
        {
            // Arrange
            UploadDocumentDTO validDTO = new() { Title = "test" };
            _blobStorageRepositoryMock.Setup(_ => _.UploadBlob(It.IsAny<string>(), _documentFileMock.Object));

            // Act
            IActionResult result = await _controller.UploadDocument(_documentFileMock.Object, validDTO); 

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact] 
        public async Task UploadDocument_EmptyOrNullTitle_ReturnsBadRequest()
        {
            // Arrange
            UploadDocumentDTO emptyTitleDTO = new() { Title = "" };
            UploadDocumentDTO nullTitleDTO = new() { Title = null };
            SetUpValidUploadDocument();

            // Act 
            IActionResult emptyTitleResult = await _controller.UploadDocument(_documentFileMock.Object, emptyTitleDTO);
            IActionResult nullTitleResult = await _controller.UploadDocument(_documentFileMock.Object, nullTitleDTO);
            
            // Assert
            Assert.IsType<BadRequestObjectResult>(emptyTitleResult);
            Assert.IsType<BadRequestObjectResult>(nullTitleResult);
        }

        [Fact]
        public async Task UploadDocument_InvalidEdges_ReturnsBadRequest()
        {
            // Arrange
            UploadDocumentDTO nullEdgePropertiesDTO = new()
            {
                Title = "test",
                ChildEdges = [new ChildEdge { ChildId = null, ChildLabel = null }],
                ParentEdges = [new ParentEdge { ParentId = null, ParentLabel = null }]
            };
            UploadDocumentDTO emptyEdgePropertiesDTO = new()
            {
                Title = "test",
                ChildEdges = [new ChildEdge { ChildId = "", ChildLabel = "" }],
                ParentEdges = [new ParentEdge { ParentId = "", ParentLabel = "" }]
            };
            SetUpValidUploadDocument();

            // Act
            IActionResult nullEdgePropertiesResult = await _controller.UploadDocument(_documentFileMock.Object, nullEdgePropertiesDTO);
            IActionResult emptyEdgePropertiesResult = await _controller.UploadDocument(_documentFileMock.Object, emptyEdgePropertiesDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullEdgePropertiesResult);
            Assert.IsType<BadRequestObjectResult>(emptyEdgePropertiesResult);
        }

        [Fact]
        public async Task UploadDocument_ValidDocument_ReturnsOk()
        {
            // Arrange
            UploadDocumentDTO validDTO = new() { Title = "test" };
            SetUpValidUploadDocument();
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act 
            IActionResult result = await _controller.UploadDocument(_documentFileMock.Object, validDTO);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task UpdateDocumentFile_EmptyDocument_ReturnsBadRequest()
        {
            // Arrange
            UpdateDocumentDTO validDTO = new() { DocumentProperties = _documentProperties };
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.UpdateDocumentFile(_documentFileMock.Object, validDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task UpdateDocumentFile_EmptyOrNullTitle_ReturnsBadRequest()
        {
            // Arrange
            _documentProperties.Title = null;
            UpdateDocumentDTO nullTitleDTO = new() { DocumentProperties = _documentProperties };
            _documentProperties.Title = "";
            UpdateDocumentDTO emptyTitleDTO = new() { DocumentProperties = _documentProperties };
            SetUpValidUploadDocument(); 

            // Act
            IActionResult nullTitleResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, nullTitleDTO);
            IActionResult emptyTitleResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, emptyTitleDTO);
            
            // Assert
            Assert.IsType<BadRequestObjectResult>(nullTitleResult);
            Assert.IsType<BadRequestObjectResult>(emptyTitleResult);
        }

        [Fact]
        public async Task UpdateDocumentFile_InvalidEdges_ReturnsBadRequest()
        {
            // Arrange
            UpdateDocumentDTO nullEdgePropertiesDTO = new()
            {
                DocumentProperties = _documentProperties,
                ChildEdges = [new ChildEdge { ChildId = null, ChildLabel = null }],
                ParentEdges = [new ParentEdge { ParentId = null, ParentLabel = null }]
            };
            UpdateDocumentDTO emptyEdgePropertiesDTO = new()
            {
                DocumentProperties = _documentProperties,
                ChildEdges = [new ChildEdge { ChildId = "", ChildLabel = "" }],
                ParentEdges = [new ParentEdge { ParentId = "", ParentLabel = "" }]
            };
            SetUpValidUploadDocument(); 

            // Act
            IActionResult nullEdgePropertiesResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, nullEdgePropertiesDTO);
            IActionResult emptyEdgePropertiesResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, emptyEdgePropertiesDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullEdgePropertiesResult);
            Assert.IsType<BadRequestObjectResult>(emptyEdgePropertiesResult);
        }

        [Fact]
        public async Task UpdateDocumentFile_InvalidVersion_ReturnsBadRequest()
        {
            // Arrange
            _documentProperties.Version = -2;
            UpdateDocumentDTO negativeVersionDTO = new() { DocumentProperties = _documentProperties };
            _documentProperties.Version = 0;
            UpdateDocumentDTO zeroVersionDTO = new() { DocumentProperties = _documentProperties };
            SetUpValidUploadDocument(); 

            // Act
            IActionResult negativeVersionResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, negativeVersionDTO);
            IActionResult zeroVersionResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, zeroVersionDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(negativeVersionResult);
            Assert.IsType<BadRequestObjectResult>(zeroVersionResult);
        }

        [Fact]
        public async Task UpdateDocumentFile_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange 
            _documentProperties.Id = null;
            UpdateDocumentDTO nullIdDTO = new() { DocumentProperties = _documentProperties };
            _documentProperties.Id = "";
            UpdateDocumentDTO emptyIdDTO = new() { DocumentProperties = _documentProperties };
            SetUpValidUploadDocument();

            // Act 
            IActionResult nullIdResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, nullIdDTO);
            IActionResult emptyIdResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, emptyIdDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task UpdateDocumentFile_NullOrEmptyVersionId_ReturnsBadRequest()
        {
            // Arrange 
            _documentProperties.VersionId = null;
            UpdateDocumentDTO nullVersionIdDTO = new() { DocumentProperties = _documentProperties };
            _documentProperties.VersionId = "";
            UpdateDocumentDTO emptyVersionIdDTO = new() { DocumentProperties = _documentProperties };
            SetUpValidUploadDocument();

            // Act 
            IActionResult nullVersionIdResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, nullVersionIdDTO);
            IActionResult emptyVersionIdResult = await _controller.UpdateDocumentFile(_documentFileMock.Object, emptyVersionIdDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullVersionIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyVersionIdResult);
        }

        [Fact]
        public async Task UpdateDocumentFile_ValidDocument_ReturnsOk()
        {
            // Arrange
            UpdateDocumentDTO validDTO = new() { DocumentProperties = _documentProperties };
            SetUpValidUploadDocument();
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act 
            IActionResult result = await _controller.UpdateDocumentFile(_documentFileMock.Object, validDTO);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task DeleteAllDocumentVersions_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange 
            SetUpValidDeleteAllDocumentVersions();

            // Act
            IActionResult nullIdResult = await _controller.DeleteAllDocumentVersions(null);
            IActionResult emptyIdResult = await _controller.DeleteAllDocumentVersions("");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task DeleteAllDocumentVersions_PartialDelete_ReturnsCorrectStatus()
        {
            // Arrange
            string failId = "2";
            SetUpValidDeleteAllDocumentVersions();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(failId)).ReturnsAsync(false);

            // Act
            IActionResult result = await _controller.DeleteAllDocumentVersions(_exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(207, objectResult.StatusCode);
            Assert.Equal("Some documents failed to delete or were partially deleted. " +
                    $"The id's of documents that failed to delete or were partially deleted are: {failId}", stringResult);
        }

        [Fact]
        public async Task DeleteAllDocumentVersions_ValidId_ReturnsOk()
        {
            // Arrange 
            SetUpValidDeleteAllDocumentVersions();

            // Act 
            IActionResult result = await _controller.DeleteAllDocumentVersions(_exampleId);

            // Assert
            Assert.IsType<OkObjectResult>(result); 
        }

        [Fact]
        public async Task DeleteDocumentVersion_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange 
            SetUpValidDeleteDocumentVersion();

            // Act
            IActionResult nullIdResult = await _controller.DeleteDocumentVersion(null, null, null);
            IActionResult emptyIdResult = await _controller.DeleteDocumentVersion("", null, null);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task DeleteDocumentVersion_NonExistentGremlinId_ReturnsNotFound()
        {
            // Arrange
            SetUpValidDeleteDocumentVersion();
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion("ghjshe", null, null);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }
        
        [Fact]
        public async Task DeleteDocumentVersion_VersionControlUpdateFail_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel("id", _exampleId, "document")).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties("document", It.IsAny<string>(), It.IsAny<Dictionary<string, object>>())).Throws<Exception>();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(It.IsAny<string>())).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));
            _searchTableRepositoryMock.Setup(_ => _.DeleteSearchTable(It.IsAny<string>())).ReturnsAsync(new Nest.DeleteResponse { });
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act 
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "nextId");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }
        
        [Fact]
        public async Task DeleteDocumentVersion_PartiallyDeletedAndPreviousNotUpdated_ReturnsCorrectStatus()
        {
            // Arrange
            SetUpValidDeleteDocumentVersion();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(It.IsAny<string>())).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "invalid");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(207, objectResult.StatusCode);
            Assert.Equal("The document was only partially deleted, " +
                    "and the newer version of the deleted document was not updated properly.", stringResult);
        }

        [Fact] 
        public async Task DeleteDocumentVersion_PartiallyDeleted_ReturnsCorrectStatus()
        {
            // Arrange
            SetUpValidDeleteDocumentVersion();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(It.IsAny<string>())).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "nextId");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(207, objectResult.StatusCode);
            Assert.Equal("The document was only partially deleted.", stringResult);
        }
        
        [Fact]
        public async Task DeleteDocumentVersion_PreviousNotUpdated_ReturnsCorrectStatus()
        {
            // Arrange
            SetUpValidDeleteDocumentVersion();
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "invalid");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(207, objectResult.StatusCode);
            Assert.Equal("The newer version of the deleted document was not updated properly.", stringResult);
        }

        [Fact]
        public async Task DeleteDocumentVersion_AllDeletesFailed_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel("id", _exampleId, "document")).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties("document", It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties("document", "invalid", It.IsAny<Dictionary<string, object>>())).Throws<Exception>();
            _blobStorageRepositoryMock.Setup(_ => _.DeleteBlob(_exampleId)).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(_exampleId, It.IsAny<string>())).Throws(new Exception());
            _searchTableRepositoryMock.Setup(_ => _.DeleteSearchTable(_exampleId)).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "nextId");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("The document deletion failed.", stringResult);
        }

        [Fact]
        public async Task DeleteDocumentVersion_ValidInput_ReturnsOk()
        {
            // Arrange
            SetUpValidDeleteDocumentVersion();
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteDocumentVersion(_exampleId, "previousId", "nextId");

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task SearchDocuments_InvalidPagination_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidSearchDocuments();

            // Act
            IActionResult invalidPageNumberResult = await _controller.SearchDocuments("Test search string", null, true, -1, 10);
            IActionResult invalidPageSizeResult = await _controller.SearchDocuments("Test search string", null, true, 1, 0);

            // Assert
            Assert.IsType<BadRequestObjectResult>(invalidPageNumberResult);
            Assert.IsType<BadRequestObjectResult>(invalidPageSizeResult);
        }

        [Fact]
        public async Task SearchDocuments_InvalidDateFormat_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidSearchDocuments();
            SearchDTO invalidDateDTO = new() { DocumentPropertyFilters = [], FromDate = "2024-03-23T0o:38:1Z", ToDate = "2024-03-23T0:38:103Z" };

            // Act
            IActionResult result = await _controller.SearchDocuments(null, invalidDateDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task SearchDocuments_EmptyOrNullTagIds_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidSearchDocuments();
            SearchDTO nullTagIdDTO = new() { TagIds = ["1", "2", null, "3"] };
            SearchDTO emptyTagIdDTO = new() { TagIds = ["1", "2", "", "3"] };

            // Act 
            IActionResult nullTagIdResult = await _controller.SearchDocuments(null, nullTagIdDTO);
            IActionResult emptyTagIdResult = await _controller.SearchDocuments(null, emptyTagIdDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullTagIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyTagIdResult);
        }

        [Fact]
        public async Task SearchDocuments_ElasticsearchError_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.SearchDocuments("This is a test", null);
            
            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task SearchDocuments_FilterSearchThrowsException_ReturnsInternalServerError()
        {
            // Arrange 
            _metadataRepositoryMock.Setup(_ => _.FilterSearch(
                "document",
                It.IsAny<List<VertexIdentificator>>(),
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<Dictionary<string, object?>>(),
                It.IsAny<List<string>>())).Throws(new Exception());
            SearchDTO validDTO = new() { DocumentPropertyFilters = [], FromDate = "2024-03-23T00:38:15Z", ToDate = "2024-03-27T00:45:15Z" };
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.SearchDocuments(null, validDTO);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task SearchDocuments_ValidInput_ReturnsOK()
        {
            // Arrange 
            SetUpValidSearchDocuments();
            SearchDTO validDTO = new() { DocumentPropertyFilters = [], 
                FromDate = "2024-03-23T00:38:15Z", 
                ToDate = "2024-03-27T00:45:15Z", 
                RelatedVertices = [new VertexIdentificator { Id = "test", Label = "location"}] };
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult textAndFilterResult = await _controller.SearchDocuments("Test search string", validDTO);
            IActionResult textResult = await _controller.SearchDocuments("Test search string", null);
            IActionResult filterResult = await _controller.SearchDocuments(null, validDTO);

            // Assert
            Assert.IsType<OkObjectResult>(textAndFilterResult);
            Assert.IsType<OkObjectResult>(textResult);
            Assert.IsType<OkObjectResult>(filterResult);
        }

        [Fact]
        public async Task GeneratePDF_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidGenereatePDF();

            // Act
            IActionResult nullIdResult = await _controller.GeneratePdf(null);
            IActionResult emptyIdResult = await _controller.GeneratePdf("");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task GeneratePDF_NonExsistentBlobId_ReturnsNotFound()
        {
            // Arrange
            SetUpValidGenereatePDF();
            _blobStorageRepositoryMock.Setup(_ => _.GetBlob(_exampleId)).Throws(new RequestFailedException(404, "Blob not found"));

            // Act 
            IActionResult result = await _controller.GeneratePdf(_exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(404, objectResult.StatusCode);
        }

        [Fact]
        public async Task GeneratePDF_ExceptionThrownByGetBlob_ReturnsInternalServerError()
        {
            // Arrange
            _blobStorageRepositoryMock.Setup(service => service.GetBlob(_exampleId)).Throws(new Exception());

            // Act
            IActionResult result = await _controller.GeneratePdf(_exampleId);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task GeneratePDF_ValidBlobId_ReturnsFile()
        {
            // Arrange
            SetUpValidGenereatePDF();

            // Act
            IActionResult result = await _controller.GeneratePdf(_exampleId);

            // Assert
            Assert.IsType<FileStreamResult>(result);
        }
    }
}