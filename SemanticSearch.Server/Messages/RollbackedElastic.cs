namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if a rollback in Elasticsearch was succsessful
    /// </summary>
    public class RollbackedElastic : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
