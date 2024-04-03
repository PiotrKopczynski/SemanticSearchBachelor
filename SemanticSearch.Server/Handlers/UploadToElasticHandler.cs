using NServiceBus.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.Sagas;

namespace SemanticSearch.Server.Handlers
{
    /// <summary>
    /// Handles the command for uploading a document to Elasticsearch.
    /// Publishes an event that reflects the result of the upload.
    /// </summary>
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

                await context.SendLocal(new UploadedToElastic { DocumentId = message.DocumentId });
            }
            catch (Exception e)
            {
                log.Error($"Failed to upload document to ElasticSearch with exception: {e.Message}");

                await context.SendLocal(new FailedElastic { DocumentId = message.DocumentId });
            }
        }
    }
}
