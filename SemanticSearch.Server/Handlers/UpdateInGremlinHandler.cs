using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;

namespace SemanticSearch.Server.Handlers
{
    /// <summary>
    /// Handles the command for updating a document in Gremlin.
    /// Publishes an event if the update was successful
    /// </summary>
    public class UpdateInGremlinHandler : IHandleMessages<UpdateInGremlin>
    {
        private readonly IMetadataRepository _metadataRepository;

        public UpdateInGremlinHandler(IMetadataRepository metadataRepository)
        {
            _metadataRepository = metadataRepository;
        }

        public async Task Handle(UpdateInGremlin message, IMessageHandlerContext context)
        {
            // Need to create a dictionary with the properties we want to update
            Dictionary<string, object> propertiesToUpdate = new()
            {
                ["nextVersionId"] = message.DocumentId,
                ["isDepreciated"] = true,
                ["depreciationDate"] = message.CreationTimeStamp
            };

            await _metadataRepository.SetEntityProperties("document", message.PreviousVersionId, propertiesToUpdate);
            
            await context.SendLocal(new UpdatedInGremlin { DocumentId = message.DocumentId});
        }
    }
}
