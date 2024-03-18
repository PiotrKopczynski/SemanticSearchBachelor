using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;

namespace SemanticSearch.Server.Handlers
{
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

            await context.Publish(new RollbackedElastic { DocumentId = message.DocumentId });
        }
    }
}
