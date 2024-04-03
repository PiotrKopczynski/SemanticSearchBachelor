using NServiceBus.Logging;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Sagas
{
    /// <summary>
    /// Saga orchestrator that orchestrates the process of uploading a document to Elasticsearch and Gremlin.
    /// If the upload of a document is an update of a exsisting document, 
    /// then the saga will aslo update the previous document version in Gremlin.
    /// The orchestrator sends commands to upload to the two databases sequentially.
    /// The handlers for each database publishes events based on the upload result, which the orchestrator subscribes to.
    /// The orcehstrator handles the events by either marking the upload as successful or rollbacking the databases.
    /// </summary>
    public class UploadDocumentPolicy : Saga<UploadDocumentPolicy.SagaData>, 
        IAmStartedByMessages<UploadDocument>, 
        IAmStartedByMessages<UploadedToElastic>, 
        IAmStartedByMessages<UploadedToGremlin>,
        IAmStartedByMessages<FailedElastic>,
        IAmStartedByMessages<FailedGremlin>,
        IAmStartedByMessages<RollbackedElastic>,
        IAmStartedByMessages<RollbackedBlob>,
        IAmStartedByMessages<UpdatedInGremlin>
    {
        static readonly ILog log = LogManager.GetLogger<UploadDocumentPolicy>();
        readonly int MaxRetryAttempts = 5;

        public async Task Handle(UploadDocument message, IMessageHandlerContext context)
        {
            Data.DocumentText = message.DocumentText;
            Data.DocumentInitialText = message.DocumentInitialText;
            Data.DocumentProperties = message.DocumentProperties;
            Data.DocumentId = message.DocumentId;
            Data.ParentEdges = message.ParentEdges;
            Data.ChildEdges = message.ChildEdges;
            Data.IsUpdate = message.IsUpdate;   

            await context.SendLocal(new UploadToElastic { 
                DocumentId = message.DocumentId, 
                DocumentText = message.DocumentText, 
                DocumentInitialText = message.DocumentInitialText,
                Title = message.DocumentProperties.Title });
        }

        public async Task Handle(UploadedToElastic message, IMessageHandlerContext context)
        {
            if (Data.DocumentId == null || Data.DocumentProperties == null)
            {
                log.Error("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToElastic");
                throw new ArgumentException("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToElastic");
            }
            else
            {
                await context.SendLocal(new UploadToGremlin
                {
                    DocumentId = Data.DocumentId,
                    DocumentProperties = Data.DocumentProperties,
                    ChildEdges = Data.ChildEdges,
                    ParentEdges = Data.ParentEdges
                });
            }
        }

        public async Task Handle(UploadedToGremlin message, IMessageHandlerContext context)
        {
            if (Data.IsUpdate)
            {
                if (Data.DocumentProperties == null || Data.DocumentProperties.PreviousVersionId == null)
                {
                    log.Error("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UpdateInGremlin");
                    throw new ArgumentException("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UpdateInGremlin");
                }

                await context.SendLocal(new UpdateInGremlin { 
                    DocumentId = message.DocumentId, 
                    PreviousVersionId = Data.DocumentProperties.PreviousVersionId, 
                    CreationTimeStamp = Data.DocumentProperties.CreationTimestamp});
            }
            else
            {
                MarkAsComplete();
            }
        }

        public async Task Handle(FailedElastic message, IMessageHandlerContext context)
        {
            if (Data.ElasticRetries >= MaxRetryAttempts)
            {
                await context.SendLocal(new RollbackBlob { DocumentId = message.DocumentId });
            }
            else
            {
                if (Data.DocumentText == null || Data.DocumentProperties == null || Data.DocumentInitialText == null)
                {
                    log.Error("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToElastic");
                    throw new ArgumentException("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToElastic");
                }

                Data.ElasticRetries += 1;

                log.Info($"Retrying to upload {message.DocumentId} to Elasticsearch. This is retry attempt number: {Data.ElasticRetries}");

                await context.SendLocal(new UploadToElastic
                {
                    DocumentId = message.DocumentId,
                    DocumentText = Data.DocumentText,
                    DocumentInitialText = Data.DocumentInitialText,
                    Title = Data.DocumentProperties.Title
                });
            }
        }

        public async Task Handle(FailedGremlin message, IMessageHandlerContext context)
        {
            if (Data.GremlinRetries >= MaxRetryAttempts)
            {
                await context.SendLocal(new RollbackElastic { DocumentId = message.DocumentId });
                await context.SendLocal(new RollbackBlob{ DocumentId = message.DocumentId });
            }
            else
            {
                if (Data.DocumentProperties == null)
                {
                    log.Error("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToGremlin");
                    throw new ArgumentException("The UploadDocumentPolicy Saga did not contain the necessary Saga data for sending UploadToGremlin");
                }

                Data.GremlinRetries += 1;

                log.Info($"Retrying {message.DocumentId} to Gremlin. This is retry attempt number: {Data.GremlinRetries}");

                await context.SendLocal(new UploadToGremlin
                {
                    DocumentId = message.DocumentId,
                    DocumentProperties = Data.DocumentProperties,
                    ChildEdges = Data.ChildEdges,
                    ParentEdges = Data.ParentEdges
                });
            }
        }

        public Task Handle(RollbackedElastic message, IMessageHandlerContext context)
        {
            if (Data.BlobIsRollbacked)
            {
                log.Info("Was not able to upload document to Gremlin. Completed rollback of Elasticsearch and Blob.");

                MarkAsComplete();
                return Task.CompletedTask;
            }
            else
            {
                Data.ElasticIsRollbacked = true;
                return Task.CompletedTask;
            }
        }

        public Task Handle(RollbackedBlob message, IMessageHandlerContext context)
        {
            // Check to see if it was the upload to Gremlin that failed. If that is the case, 
            // then we need to rollback both Blob and Elasticsearch
            if (Data.GremlinRetries >= MaxRetryAttempts)
            {
                if (Data.ElasticIsRollbacked)
                {
                    log.Info("Was not able to upload document to Gremlin. Completed rollback of Elasticsearch and Blob.");

                    MarkAsComplete();
                    return Task.CompletedTask;
                }
                else
                {
                    Data.BlobIsRollbacked = true;
                    return Task.CompletedTask;
                }
            }
            else
            {
                log.Info("Was not able to upload document to Elasticsearch. Completed rollback of Blob.");

                MarkAsComplete();
                return Task.CompletedTask;
            }
        }

        public Task Handle(UpdatedInGremlin message, IMessageHandlerContext context)
        {
            MarkAsComplete();
            return Task.CompletedTask;
        }

        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<SagaData> mapper)
        {
            mapper.MapSaga(saga => saga.DocumentId)
                .ToMessage<UploadDocument>(msg => msg.DocumentId)
                .ToMessage<UploadedToElastic>(msg => msg.DocumentId)
                .ToMessage<UploadedToGremlin>(msg => msg.DocumentId)
                .ToMessage<FailedElastic>(msg => msg.DocumentId)
                .ToMessage<FailedGremlin>(msg => msg.DocumentId)
                .ToMessage<RollbackedElastic>(msg => msg.DocumentId)
                .ToMessage<RollbackedBlob>(msg => msg.DocumentId)
                .ToMessage<UpdatedInGremlin>(msg => msg.DocumentId);
        }

        public class SagaData : ContainSagaData
        {
            public string? DocumentId { get; set; }
            public string? DocumentText { get; set; }
            public string? DocumentInitialText { get; set; }
            public int ElasticRetries { get; set; } = 0;
            public int GremlinRetries {  get; set; } = 0;
            public bool BlobIsRollbacked { get; set; } = false;
            public bool ElasticIsRollbacked { get; set; } = false;
            public DocumentProperties? DocumentProperties{ get; set; }
            public List<ChildEdge>? ChildEdges { get; set; }
            public List<ParentEdge>? ParentEdges { get; set; }
            public bool IsUpdate { get; set; }
        }
    }
}
