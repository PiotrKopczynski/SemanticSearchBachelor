using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;

namespace SemanticSearch.Server.Handlers
{
    /// <summary>
    /// Handles the command for rollbacking a previous upload to Elasticsearch.
    /// Publishes an event if the rollback is successful.
    /// </summary>
    public class RollbackElasticHandler : IHandleMessages<RollbackElastic>
    {
        private readonly ISearchTableRepository _searchTableRepository;

        public RollbackElasticHandler(ISearchTableRepository searchTableRepository)
        {
            _searchTableRepository = searchTableRepository;
        }

        public async Task Handle(RollbackElastic message, IMessageHandlerContext context)
        {
            await _searchTableRepository.DeleteSearchTable(message.DocumentId);

            await context.SendLocal(new RollbackedElastic { DocumentId = message.DocumentId });
        }
    }
}
