using Moq;
using NServiceBus.Testing;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Handlers;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Tests.Saga
{
    public class HandlersTests
    {
        private readonly TestableMessageHandlerContext _context;
        private readonly string _id;
        private readonly string _initialText;
        private readonly string _text;
        private readonly string _title;
        private readonly Mock<ISearchTableRepository> _searchTableRepositoryMock;
        private readonly Mock<IMetadataRepository> _metadataRepositoryMock;
        private readonly UploadToElastic _uploadToElasticMessage;
        private readonly UploadToGremlin _uploadToGremlinMessage;

        public HandlersTests()
        {
            // Arrange
            _context = new TestableMessageHandlerContext();
            _id = "fseekj432";
            _initialText = "Dette er en test";
            _text = "Dette er en test av handler";
            _title = "Test";
            _searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            _metadataRepositoryMock = new Mock<IMetadataRepository>();
            _uploadToElasticMessage = new UploadToElastic
            {
                DocumentId = _id,
                DocumentInitialText = _initialText,
                DocumentText = _text,
                Title = _title
            };
            _uploadToGremlinMessage = new UploadToGremlin
            {
                DocumentId = _id,
                DocumentProperties = new DocumentProperties
                {
                    CreationDate = "12-01",
                    CreationTimestamp = "2022-12-01T22:53:45Z",
                    Id = _id,
                    IsDepreciated = false,
                    DepreciationDate = "2023-10-25T10:10:45Z",
                    IsTextDocument = true,
                    NextVersionId = "",
                    PreviousVersionId = "",
                    Title = _title,
                    Version = 1,
                    VersionId = "fefs",
                    OwnerId = "examlpe",
                    OwnerEmail = "example",
                    OwnerName = "example"
                }
            };
        }

        [Fact]
        public async Task ShouldUploadToElasticAndRespond()
        {
            // Arrange
            var handler = new UploadToElasticHandler(_searchTableRepositoryMock.Object);

            // Act
            await handler.Handle(_uploadToElasticMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<UploadedToElastic>(sentMessage);
        }

        [Fact]
        public async Task ShouldSendFailedWhenElasticUploadFails()
        {
            // Arrange
            _searchTableRepositoryMock.Setup(service => service.AddSearchTable(It.IsAny<SearchTable>())).Throws(new Exception("Forced test exception"));
            var handler = new UploadToElasticHandler(_searchTableRepositoryMock.Object);

            // Act
            await handler.Handle(_uploadToElasticMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<FailedElastic>(sentMessage);
        }

        [Fact]
        public async Task ShouldUploadToGremlinAndRespond()
        {
            // Arrange
            var handler = new UploadToGremlinHandler(_metadataRepositoryMock.Object);

            // Act
            await handler.Handle(_uploadToGremlinMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<UploadedToGremlin>(sentMessage);
        }

        [Fact]
        public async Task ShouldSendFailedWhenGremlinUploadFails()
        {
            // Arrange
            _metadataRepositoryMock.Setup(service => service.CreateVertex(It.IsAny<string>(), It.IsAny<object>())).Throws(new Exception("Forced test exception"));
            var handler = new UploadToGremlinHandler(_metadataRepositoryMock.Object);

            // Act
            await handler.Handle(_uploadToGremlinMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<FailedGremlin>(sentMessage);
        }

        [Fact]
        public async Task ShouldRollbackBlobAndRespond()
        {
            // Arrange
            var blobStorageRepositoryMock = new Mock<IBlobStorageRepository>();
            var handler = new RollBackBlobHandler(blobStorageRepositoryMock.Object);
            var rollbackBlobMessage = new RollbackBlob { DocumentId = _id };

            // Act
            await handler.Handle(rollbackBlobMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<RollbackedBlob>(sentMessage);
        }

        [Fact]
        public async Task ShouldRollbackElasticAndRespond()
        {
            // Arrange
            var handler = new RollbackElasticHandler(_searchTableRepositoryMock.Object);
            var rollbackElasticMessage = new RollbackElastic { DocumentId = _id };

            // Act
            await handler.Handle(rollbackElasticMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<RollbackedElastic>(sentMessage);
        }

        [Fact]
        public async Task ShouldUpdateGremlinAndRespond()
        {
            // Arrange
            var handler = new UpdateInGremlinHandler(_metadataRepositoryMock.Object);
            var updateInGremlinMessage = new UpdateInGremlin
            {
                DocumentId = _id,
                CreationTimeStamp = "2023-10-25T10:10:45Z",
                PreviousVersionId = "1234567"
            };

            // Act
            await handler.Handle(updateInGremlinMessage, _context);

            var sentMessage = _context.SentMessages[0].Message;

            // Assert
            Assert.IsType<UpdatedInGremlin>(sentMessage);
        }
    }
}
