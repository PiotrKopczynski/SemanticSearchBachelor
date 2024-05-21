using SemanticSearch.Server.DAL;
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
        private readonly IBlobStorageRepository _blobStorageRepository;

        public RollBackBlobHandler(IBlobStorageRepository blobStorageRepository)
        {
            _blobStorageRepository = blobStorageRepository;
        }

        public async Task Handle(RollbackBlob message, IMessageHandlerContext context)
        {
            await _blobStorageRepository.DeleteBlob(message.DocumentId);

            await context.SendLocal(new RollbackedBlob { DocumentId = message.DocumentId });
        }
    }
}
