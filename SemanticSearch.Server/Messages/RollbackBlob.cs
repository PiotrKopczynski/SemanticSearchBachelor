namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command to signal the rollback of a previous upload in Azure Blob Storage
    /// </summary>
    public class RollbackBlob : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
