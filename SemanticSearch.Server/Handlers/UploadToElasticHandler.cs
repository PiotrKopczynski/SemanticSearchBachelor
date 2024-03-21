using NServiceBus.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Sagas;

namespace SemanticSearch.Server.Handlers
{
    public class UploadToElasticHandler : IHandleMessages<UploadToElastic>
    {
        static readonly ILog log = LogManager.GetLogger<UploadDocumentPolicy>();
        private readonly ISearchTableRepository _searchTableRepository;

        public UploadToElasticHandler(ISearchTableRepository searchTableRepository)
        {
            _searchTableRepository = searchTableRepository;
        }

        public async Task Handle(UploadToElastic message, IMessageHandlerContext context)
        {
            try
            {
                await _searchTableRepository.AddSearchTable(new Models.SearchTable { 
                    Id = message.DocumentId, 
                    Title = message.Title, 
                    Text = message.DocumentText, 
                    InitialText = message.DocumentInitialText});

                await context.Publish(new UploadedToElastic { DocumentId = message.DocumentId });
            }
            catch (Exception e)
            {
                log.Error($"Failed to upload document to ElasticSearch with exception: {e.Message}");

                await context.Publish(new FailedElastic { DocumentId = message.DocumentId });
            }
        }
    }
}
