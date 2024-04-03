namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if a rollback in Azure Blob Storage was succsessful
    /// </summary>
    public class RollbackedBlob : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
