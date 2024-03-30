namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command to signal the rollback of a previous upload in Elasticsearch
    /// </summary>
    public class RollbackElastic : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
