using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.Handlers
{
    /// <summary>
    /// Handles the command for rollbacking a previous upload to Azure Blob Storage.
    /// Publishes an event if the rollback is successful.
    /// </summary>
    public class RollBackBlobHandler : IHandleMessages<RollbackBlob>
    {
        private readonly IAzureStorageService _azureStorageService;

        public RollBackBlobHandler(IAzureStorageService azureStorageService)
        {
            _azureStorageService = azureStorageService;
        }

        public async Task Handle(RollbackBlob message, IMessageHandlerContext context)
        {
            await _azureStorageService.DeleteBlob(message.DocumentId);

            await context.SendLocal(new RollbackedBlob { DocumentId = message.DocumentId });
        }
    }
}
