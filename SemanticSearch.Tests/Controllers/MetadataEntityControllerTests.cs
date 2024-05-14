#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.

using Azure;
using Gremlin.Net.Driver;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.ExceptionHandling;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using System.Collections.ObjectModel;
using System.Security.Authentication;
using System.Security.Claims;

namespace SemanticSearch.Tests.Controllers
{
    public class MetadataEntityControllerTests
    {
        private readonly Mock<ILogger<MetadataEntityController>> _loggerMock;
        private readonly Mock<IMetadataRepository> _metadataRepositoryMock;
        // Here we use the real IExceptionHandler since it is a utility function used simply to avoid
        // the repetition of code in our endpoints.
        private readonly IExceptionHandler _exceptionHandler;
        private readonly IUserPermissionsService _userPermissionsService;
        private readonly MetadataEntityController _controller;
        // Arrange 
        private readonly ResultSet<dynamic> _gremlinResult = new(
                new ReadOnlyCollection<dynamic>(["1", "2", "3"]),
                new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));
        private readonly string _searchString = "KristiansandId, OsloId";
        private readonly CreateMetadataEntityDTO _validMetaDataEntityDTO = new() {
            EntityLabel = "test",
            EntityName = "test",
            ChildEdges = [new() { ChildId = "test", ChildLabel = "test" }],
            ParentEdges = [new() { ParentId = "test", ParentLabel = "test" }] };
        private readonly Dictionary<string, object> _entityProperties = new() { { "test", "test"} };
        private readonly ResultSet<dynamic> _gremlinUserPermissionsResult = new(
                new ReadOnlyCollection<dynamic>(["all"]),
                new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));

        public MetadataEntityControllerTests()
        {
            _loggerMock = new Mock<ILogger<MetadataEntityController>>();
            _metadataRepositoryMock = new Mock<IMetadataRepository>();
            _exceptionHandler = new ExceptionHandler(new Mock<ILogger<ExceptionHandler>>().Object);
            _userPermissionsService = new UserPermissionsService(_exceptionHandler);
            _controller = new MetadataEntityController(_metadataRepositoryMock.Object, _loggerMock.Object, _exceptionHandler, _userPermissionsService);
            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim("groups", "groupId"),
            }));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        private void SetUpValidCreateMetadataEntity()
        {
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.CreateVertex(It.IsAny<string>(), It.IsAny<object>()));
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));
        }

        [Fact]
        public async Task SearchMetadataEntityByName_NullOrEmptyLabel_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityNames(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(_gremlinResult);

            // Act
            IActionResult nullLabelResult = await _controller.SearchMetadataEntityByName(null, null);
            IActionResult emptyLabelResult = await _controller.SearchMetadataEntityByName("", null);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task SearchMetadataEntityByName_AuthenticationException_ReturnsServiceUnavailable()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityNames(It.IsAny<string>(), It.IsAny<string>())).Throws(new AuthenticationException());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.SearchMetadataEntityByName("test", null);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(503, objectResult.StatusCode);
            Assert.Equal("A service was unavailable while processing the request.", stringResult);
        }

        [Fact]
        public async Task SearchMetadataEntityByName_RequestFailedException_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityNames(It.IsAny<string>(), It.IsAny<string>())).Throws(new RequestFailedException("test"));
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.SearchMetadataEntityByName("test", null);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("A service failed to process the request.", stringResult);
        }

        [Fact]
        public async Task SearchMetadataEntityByName_TimeoutException_ReturnsRequestTimedOut()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityNames(It.IsAny<string>(), It.IsAny<string>())).Throws(new TimeoutException());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.SearchMetadataEntityByName("test", null);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(408, objectResult.StatusCode);
            Assert.Equal("The request to one of the services timed out.", stringResult);
        }

        [Fact]
        public async Task SearchMetadataEntityByName_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityNames(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(_gremlinResult);
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act 
            IActionResult result = await _controller.SearchMetadataEntityByName("test", _searchString);
            IActionResult emptySearchStringresult = await _controller.SearchMetadataEntityByName("test", "");
            IActionResult nullSearchStringresult = await _controller.SearchMetadataEntityByName("test", null);

            // Assert
            Assert.IsType<OkObjectResult>(result);
            Assert.IsType<OkObjectResult>(emptySearchStringresult);
            Assert.IsType<OkObjectResult>(nullSearchStringresult);
        }

        [Fact]
        public async Task SearchEntityLabels_Exception_ReturnsInternalServerError()
        {
            // Arrange 
            _metadataRepositoryMock.Setup(_ => _.SearchEntityLabels(It.IsAny<String>())).Throws(new Exception());

            // Act
            IActionResult result = await _controller.SearchEntityLabels(_searchString);

            // Assert 
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task SearchEntityLabels_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SearchEntityLabels(It.IsAny<String>())).ReturnsAsync(_gremlinResult);

            // Act
            IActionResult result = await _controller.SearchEntityLabels(_searchString);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task CreateMetadataEntity_NullOrEmptyLabel_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidCreateMetadataEntity();
            CreateMetadataEntityDTO nullLabelDTO = new() { EntityLabel = null, EntityName = "test" };
            CreateMetadataEntityDTO emptyLabelDTO = new() { EntityLabel = "", EntityName = "test" };

            // Act
            IActionResult nullLabelresult = await _controller.CreateMetadataEntity(nullLabelDTO);
            IActionResult emptyLabelresult = await _controller.CreateMetadataEntity(emptyLabelDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelresult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelresult);
        }

        [Fact]
        public async Task CreateMetadataEntity_NullOrEmptyName_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidCreateMetadataEntity();
            CreateMetadataEntityDTO nullNameDTO = new() { EntityLabel = "test", EntityName = null };
            CreateMetadataEntityDTO emptyNameDTO = new() { EntityLabel = "test", EntityName = "" };

            // Act
            IActionResult nullNameResult = await _controller.CreateMetadataEntity(nullNameDTO);
            IActionResult emptyNameResult = await _controller.CreateMetadataEntity(emptyNameDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullNameResult);
            Assert.IsType<BadRequestObjectResult>(emptyNameResult);
        }

        [Fact]
        public async Task CreateMetadataEntity_InvalidEdges_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidCreateMetadataEntity();
            ChildEdge childEdge = new() { ChildId = "", ChildLabel = null };
            ParentEdge parentEdge = new() { ParentId = null, ParentLabel = "" };
            CreateMetadataEntityDTO invalidEdgesDTO = new() { EntityLabel = "test", EntityName = "test", ChildEdges = [childEdge], ParentEdges = [parentEdge] };

            // Act
            IActionResult result = await _controller.CreateMetadataEntity(invalidEdgesDTO);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateMetadataEntity_DocumentLabel_ReturnsBadRequest()
        {
            // Arrange
            SetUpValidCreateMetadataEntity();
            CreateMetadataEntityDTO documentLabelDTO = new() { EntityLabel = "document", EntityName = "test" };

            // Act
            IActionResult result = await _controller.CreateMetadataEntity(documentLabelDTO);

            // Assert
            var objectResult = Assert.IsType<BadRequestObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal("The entity label can not be document!", stringResult);
        }

        [Fact]
        public async Task CreateMetadataEntity_EntityAlreadyExsists_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);
            _metadataRepositoryMock.Setup(_ => _.CreateVertex(It.IsAny<string>(), It.IsAny<object>()));
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult result = await _controller.CreateMetadataEntity(_validMetaDataEntityDTO);

            // Assert
            var objectResult = Assert.IsType<BadRequestObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal("A test already exists with the name: test", stringResult);
        }

        [Fact]
        public async Task CreateMetadataEntity_CreateEdgeException_TriggersRollbackAndReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.CreateVertex(It.IsAny<string>(), It.IsAny<object>()));
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult result = await _controller.CreateMetadataEntity(_validMetaDataEntityDTO);

            // Assert 
            var objectResult = Assert.IsType<BadRequestObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal("The entity could not be created.", stringResult);
        }

        [Fact]
        public async Task CreateMetadataEntity_FailedRollback_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.VertexExistsByPropertyAndLabel(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
            _metadataRepositoryMock.Setup(_ => _.CreateVertex(It.IsAny<string>(), It.IsAny<object>()));
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());

            // Act
            IActionResult result = await _controller.CreateMetadataEntity(_validMetaDataEntityDTO);

            // Assert 
            var objectResult = Assert.IsType<ObjectResult>(result);
            string? stringResult = objectResult.Value as string;
            Assert.Equal(500, objectResult.StatusCode);
            Assert.Equal("An unexpected server error occured. The entity was created incorrectly.", stringResult);
        }

        [Fact]
        public async Task CreateMetadataEntity_ValidInput_ReturnsOk()
        {
            // Arrange 
            SetUpValidCreateMetadataEntity();
            CreateMetadataEntityDTO noEdgesDTO = new() { EntityLabel = "test", EntityName = "test" };

            // Act
            IActionResult edgesResult = await _controller.CreateMetadataEntity(_validMetaDataEntityDTO);
            IActionResult noEdgesResult = await _controller.CreateMetadataEntity(noEdgesDTO);

            // Assert
            Assert.IsType<OkObjectResult>(edgesResult);
            Assert.IsType<OkObjectResult>(noEdgesResult);
        }

        [Fact]
        public async Task DeleteMetadataEntity_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullIdResult = await _controller.DeleteMetadataEntity(null, "test");
            IActionResult emptyIdResult = await _controller.DeleteMetadataEntity("", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task DeleteMetadataEntity_NullOrEmptyLabel_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullLabelResult = await _controller.DeleteMetadataEntity("test", null);
            IActionResult emptyLabelResult = await _controller.DeleteMetadataEntity("test", "");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task DeleteMetadataEntity_ExceptionFromDeleteVertex_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());

            // Act
            IActionResult result = await _controller.DeleteMetadataEntity("test", "test");

            // Assert 
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteMetadataEntity_SuccessfulDeleteVertexRetry_ReturnsOk()
        {
            // Arrange
            int attempt = 0;
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>())).Callback(() =>
            {
                if (attempt < 2)
                {
                    attempt++;
                    throw new Exception();
                }
            });

            // Act
            IActionResult result = await _controller.DeleteMetadataEntity("test", "test");

            // Assert
            Assert.IsType<OkObjectResult>(result);

        }

        [Fact]
        public async Task DeleteMetadataEntity_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteVertex(It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult result = await _controller.DeleteMetadataEntity("test", "test");

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task UpdateMetadataEntityProperties_NullOrEmptyId_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));

            // Act
            IActionResult nullIdResult = await _controller.UpdateMetadataEntityProperties(null, "test", _entityProperties);
            IActionResult emptyIdResult = await _controller.UpdateMetadataEntityProperties("", "test", _entityProperties);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task UpdateMetadataEntityProperties_NullOrEmptyLabel_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));

            // Act
            IActionResult nullLabelResult = await _controller.UpdateMetadataEntityProperties("test", null, _entityProperties);
            IActionResult emptyLabelResult = await _controller.UpdateMetadataEntityProperties("test", "", _entityProperties);

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task UpdateMetadataEntityProperties_EmptyProperties_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));

            // Act
            IActionResult result = await _controller.UpdateMetadataEntityProperties("test", "test", []);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task UpdateMetadataEntityProperties_ExceptionFromSetEntityProperties_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>())).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.UpdateMetadataEntityProperties("test", "test", _entityProperties);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateMetadataEntityProperties_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.SetEntityProperties(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()));
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.UpdateMetadataEntityProperties("test", "test", _entityProperties);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task CreateRelationship_NullOrEmptyFromId_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullIdResult = await _controller.CreateRelationship("test", null, "test", "test");
            IActionResult emptyIdResult = await _controller.CreateRelationship("test", "", "test", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task CreateRelationship_NullOrEmptyToId_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullIdResult = await _controller.CreateRelationship("test", "test", "test", null);
            IActionResult emptyIdResult = await _controller.CreateRelationship("test", "test", "test", "");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task CreateRelationship_NullOrEmptyFromLabel_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullLabelResult = await _controller.CreateRelationship(null, "test", "test", "test");
            IActionResult emptyLabelResult = await _controller.CreateRelationship("", "test", "test", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task CreateRelationship_NullOrEmptyToLabel_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullLabelResult = await _controller.CreateRelationship("test", "test", null, "test");
            IActionResult emptyLabelResult = await _controller.CreateRelationship("test", "test", "", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task CreateRelationship_ExceptionFromCreateEdge_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.CreateRelationship("test", "test", "test", "test");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task CreateRelationship_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.CreateEdge(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.CreateRelationship("test", "test", "test", "test");

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task DeleteRelationship_NullOrEmptyId1_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullIdResult = await _controller.DeleteRelationship("test", null, "test", "test");
            IActionResult emptyIdResult = await _controller.DeleteRelationship("test", "", "test", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task DeleteRelationship_NullOrEmptyId2_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullIdResult = await _controller.DeleteRelationship("test", "test", "test", null);
            IActionResult emptyIdResult = await _controller.DeleteRelationship("test", "test", "test", "");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullIdResult);
            Assert.IsType<BadRequestObjectResult>(emptyIdResult);
        }

        [Fact]
        public async Task DeleteRelationship_NullOrEmptyLabel1_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullLabelResult = await _controller.DeleteRelationship(null, "test", "test", "test");
            IActionResult emptyLabelResult = await _controller.DeleteRelationship("", "test", "test", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task DeleteRelationship_NullOrEmptyLabel2_ReturnsBadRequest()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));

            // Act
            IActionResult nullLabelResult = await _controller.DeleteRelationship("test", "test", null, "test");
            IActionResult emptyLabelResult = await _controller.DeleteRelationship("test", "test", "", "test");

            // Assert
            Assert.IsType<BadRequestObjectResult>(nullLabelResult);
            Assert.IsType<BadRequestObjectResult>(emptyLabelResult);
        }

        [Fact]
        public async Task DeleteRelationship_ExceptionFromDeleteEdges_ReturnsInternalServerError()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Throws(new Exception());
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteRelationship("test", "test", "test", "test");

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteRelationship_ValidInput_ReturnsOk()
        {
            // Arrange
            _metadataRepositoryMock.Setup(_ => _.DeleteEdges(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));
            _metadataRepositoryMock.Setup(_ => _.GetUserGroupPermissions(It.IsAny<string>())).ReturnsAsync(_gremlinUserPermissionsResult);

            // Act
            IActionResult result = await _controller.DeleteRelationship("test", "test", "test", "test");

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }
    }
}
