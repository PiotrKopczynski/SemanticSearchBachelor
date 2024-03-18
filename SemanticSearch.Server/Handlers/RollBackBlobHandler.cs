using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.Handlers
{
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

            await context.Publish(new RollbackedBlob { DocumentId = message.DocumentId });
        }
    }
}
