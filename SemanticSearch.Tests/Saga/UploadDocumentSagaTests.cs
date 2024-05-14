using NServiceBus.Testing;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Sagas;

namespace SemanticSearch.Tests.Saga
{
    public class UploadDocumentSagaTests
    {
        private readonly UploadDocumentPolicy _saga;
        private readonly string _id;
        private readonly string _initialText;
        private readonly string _text;
        private readonly string _title;
        private readonly Server.Models.DocumentProperties _properties;
        private readonly TestableMessageHandlerContext _context;
        private readonly UploadDocumentPolicy.SagaData _defaultSagaData;
        private readonly FailedElastic _failedElasticMessage;
        private readonly FailedGremlin _failedGremlinMessage;
        private readonly RollbackBlob _rollbackBlobMessage;
        private readonly RollbackedBlob _rollbackedBlobMessage;
        private readonly UploadedToGremlin _uploadedToGremlinMessage;

        public UploadDocumentSagaTests()
        {
            // Arrange
            _saga = new UploadDocumentPolicy { Data = new UploadDocumentPolicy.SagaData() };
            _context = new TestableMessageHandlerContext();
            _id = "12345678";
            _initialText = "Det var en gang et eventyr";
            _text = "Det var en gang et eventyr om bukkene bruse";
            _title = "Bukkene bruse";
            _properties = new Server.Models.DocumentProperties
            {
                CreationDate = "12-01",
                CreationTimestamp = "2022-12-01T22:53:45Z",
                DepreciationDate = "",
                Id = _id,
                IsDepreciated = false,
                IsTextDocument = true,
                NextVersionId = "",
                PreviousVersionId = "1234567",
                Title = "Bukkene bruse",
                Version = 1,
                VersionId = _id,
                OwnerId = "examlpe",
                OwnerEmail = "example",
                OwnerName = "example"
            };
            _defaultSagaData = new UploadDocumentPolicy.SagaData
            {
                DocumentId = _id,
                BlobIsRollbacked = false,
                ChildEdges = null,
                ParentEdges = null,
                ElasticIsRollbacked = false,
                ElasticRetries = 0,
                GremlinRetries = 0,
                DocumentInitialText = _initialText,
                DocumentProperties = _properties,
                DocumentText = _text,
                IsUpdate = false
            };
            _failedElasticMessage = new FailedElastic { DocumentId = _id };
            _failedGremlinMessage = new FailedGremlin { DocumentId = _id };
            _rollbackBlobMessage = new RollbackBlob { DocumentId = _id };
            _rollbackedBlobMessage = new RollbackedBlob { DocumentId = _id };
            _uploadedToGremlinMessage = new UploadedToGremlin { DocumentId = _id };
        }

        [Fact]
        public async Task ShouldProcessUploadDocument()
        {
            // Arrange
            var uploadDocumentMessage = new UploadDocument
            {
                DocumentId = _id,
                DocumentInitialText = _initialText,
                DocumentText = _text,
                DocumentProperties = _properties,
                IsUpdate = false
            };
            var expectedUploadToElasticMessage = new UploadToElastic
            {
                DocumentId = _id,
                DocumentInitialText = _initialText,
                DocumentText = _text,
                Title = _title
            };
            var expectedSagaData = _defaultSagaData;

            // Act
            await _saga.Handle(uploadDocumentMessage, _context);

            var uploadToElasticMessage = (UploadToElastic)_context.SentMessages[0].Message;

            // Assert
            Assert.Equivalent(expectedUploadToElasticMessage, uploadToElasticMessage);
            Assert.Equivalent(expectedSagaData, _saga.Data);
        }

        [Fact]
        public async Task ShouldHandleUploadedToElastic()
        {
            // Arrange
            _saga.Data = _defaultSagaData;

            var uploadedToElasticMessage = new UploadedToElastic { DocumentId = _id };
            var expectedUploadToGremlinMessage = new UploadToGremlin { DocumentId = _id, DocumentProperties = _properties };

            // Act
            await _saga.Handle(uploadedToElasticMessage, _context);

            var uploadToGremlinMessage = (UploadToGremlin)_context.SentMessages[0].Message;

            // Assert
            Assert.Equivalent(expectedUploadToGremlinMessage, uploadToGremlinMessage);
        }

        [Fact]
        public async Task ShouldCompleteSagaAfterNewUploadToGremlin()
        {
            // Act
            await _saga.Handle(_uploadedToGremlinMessage, _context);

            // Assert
            Assert.True(_saga.Completed);
        }

        [Fact]
        public async Task ShouldUpdatePreviousVersionAfterUpdateUploadToGremlin()
        {
            // Arrange
            _saga.Data = _defaultSagaData;
            _saga.Data.IsUpdate = true;

            var expectedUpdateInGremlinMessage = new UpdateInGremlin
            {
                DocumentId = _id,
                CreationTimeStamp = "2022-12-01T22:53:45Z",
                PreviousVersionId = "1234567"
            };

            // Act 
            await _saga.Handle(_uploadedToGremlinMessage, _context);

            var updateInGremlinMessage = (UpdateInGremlin)_context.SentMessages[0].Message;

            // Assert
            Assert.Equivalent(expectedUpdateInGremlinMessage, updateInGremlinMessage);
        }

        [Fact]
        public async Task ShouldCompleteSagaAfterUpdateInGremlin()
        {
            // Arrange
            var updatedInGremlinMessage = new UpdatedInGremlin { DocumentId = _id };

            // Act
            await _saga.Handle(updatedInGremlinMessage, _context);

            // Assert
            Assert.True(_saga.Completed);
        }

        [Fact]
        public async Task ShouldRetryUploadToElastic()
        {
            // Arrange 
            _saga.Data = _defaultSagaData;

            // Act
            await _saga.Handle(_failedElasticMessage, _context);

            var messageSent = _context.SentMessages[0].Message;

            // Assert
            Assert.Equal(1, _saga.Data.ElasticRetries);
            Assert.IsType<UploadToElastic>(messageSent);
        }

        [Fact]
        public async Task ShouldRetryUploadToGremlin()
        {
            // Arrange
            _saga.Data = _defaultSagaData;

            // Act
            await _saga.Handle(_failedGremlinMessage, _context);

            var messageSent = _context.SentMessages[0].Message;

            // Assert
            Assert.Equal(1, _saga.Data.GremlinRetries);
            Assert.IsType<UploadToGremlin>(messageSent);
        }

        [Fact]
        public async Task ShouldRollbackIfUploadToElasticFails()
        {
            // Arange
            _saga.Data = _defaultSagaData;

            // Act
            // Send multiple failed messages to exceed max retries
            await _saga.Handle(_failedElasticMessage, _context);
            await _saga.Handle(_failedElasticMessage, _context);
            await _saga.Handle(_failedElasticMessage, _context);
            await _saga.Handle(_failedElasticMessage, _context);
            await _saga.Handle(_failedElasticMessage, _context);
            await _saga.Handle(_failedElasticMessage, _context);

            var rollbackBlobMessage = (RollbackBlob)_context.SentMessages[5].Message;

            // Assert
            Assert.Equal(5, _saga.Data.ElasticRetries);
            Assert.Equivalent(_rollbackBlobMessage, rollbackBlobMessage);
        }

        [Fact]
        public async Task ShouldRollbackIfUploadToGremlinFails()
        {
            // Arrange
            _saga.Data = _defaultSagaData;

            var expectedRollbackElasticMessage = new RollbackElastic { DocumentId = _id };

            // Act
            // Send multiple failed messages to exceed max retries
            await _saga.Handle(_failedGremlinMessage, _context);
            await _saga.Handle(_failedGremlinMessage, _context);
            await _saga.Handle(_failedGremlinMessage, _context);
            await _saga.Handle(_failedGremlinMessage, _context);
            await _saga.Handle(_failedGremlinMessage, _context);
            await _saga.Handle(_failedGremlinMessage, _context);

            var rollbackBlobMessage = (RollbackBlob)_context.SentMessages[6].Message;
            var rollbackElasticMessage = (RollbackElastic)_context.SentMessages[5].Message;

            // Assert
            Assert.Equal(5, _saga.Data.GremlinRetries);
            Assert.Equivalent(_rollbackBlobMessage, rollbackBlobMessage);
            Assert.Equivalent(expectedRollbackElasticMessage, rollbackElasticMessage);
        }

        [Fact]
        public async Task ShouldRequireFullRollbackWhenGremlinFails()
        {
            // Arrange
            _saga.Data.GremlinRetries = 5;

            var rollbackedElasticMessage = new RollbackedElastic { DocumentId = _id };

            // Act
            await _saga.Handle(_rollbackedBlobMessage, _context);

            // Assert
            // Both Blob and Elastic needs to be rollbacked after upload to Gremlin fails
            Assert.True(_saga.Data.BlobIsRollbacked);
            Assert.False(_saga.Completed);

            // Act
            await _saga.Handle(rollbackedElasticMessage, _context);

            // Assert
            Assert.True(_saga.Completed);
        }

        [Fact]
        public async Task ShouldOnlyRequireBlobRollbackWhenElasticFails()
        {
            // Act
            await _saga.Handle(_rollbackedBlobMessage, _context);

            // Assert
            // Only Blob needs to be rollbacked after upload to Elastic fails
            Assert.True(_saga.Completed);
        }

        [Fact]
        public async Task ShouldGetExceptionWhenSagaDataIsIncomplete()
        {
            // Act
            _saga.Data.IsUpdate = true;

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(async () => await _saga.Handle(_failedGremlinMessage, _context));
            await Assert.ThrowsAsync<ArgumentException>(async () => await _saga.Handle(_failedElasticMessage, _context));
            await Assert.ThrowsAsync<ArgumentException>(async () => await _saga.Handle(_uploadedToGremlinMessage, _context));
        }
    }
}
