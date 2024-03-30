namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if a rollback in Azure Blob Storage was succsessful
    /// </summary>
    public class RollbackedBlob : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
