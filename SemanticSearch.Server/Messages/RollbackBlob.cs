namespace SemanticSearch.Server.Messages
{
    public class RollbackBlob : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
