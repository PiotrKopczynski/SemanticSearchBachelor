using NServiceBus.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Sagas;

namespace SemanticSearch.Server.Handlers
{
    /// <summary>
    /// Handles the command for uploading a document to Gremlin.
    /// Publishes an event that reflects the result of the upload.
    /// </summary>
    public class UploadToGremlinHandler : IHandleMessages<UploadToGremlin>
    {
        static readonly ILog log = LogManager.GetLogger<UploadDocumentPolicy>();
        private readonly IMetadataRepository _metadataRepository;

        public UploadToGremlinHandler(IMetadataRepository metadataRepository)
        {
            _metadataRepository = metadataRepository;
        }

        public async Task Handle(UploadToGremlin message, IMessageHandlerContext context)
        {
            try
            {
                await _metadataRepository.CreateVertex("document", message.DocumentProperties);

                // Check whether any parent edges need to be created
                if (message.ParentEdges?.Count > 0)
                {
                    foreach (var edge in message.ParentEdges)
                    {
                        // The keys of documentEdges have been checked previously
                        await _metadataRepository.CreateEdge(edge.ParentLabel, edge.ParentId, "document", message.DocumentId);
                    }
                }

                // Check whether any child edges need to be created
                if (message.ChildEdges?.Count > 0)
                {
                    foreach (var edge in message.ChildEdges)
                    {
                        // The keys of documentEdges have been checked previously
                        await _metadataRepository.CreateEdge("document", message.DocumentId, edge.ChildLabel, edge.ChildId);
                    }
                }

                await context.SendLocal(new UploadedToGremlin { DocumentId = message.DocumentId });
            }
            catch (Exception e)
            {
                log.Error($"Failed to create a vertex for document in Gremlin with exception: {e.Message}");
                await context.SendLocal(new FailedGremlin { DocumentId = message.DocumentId });
            }   
        }
    }
}
