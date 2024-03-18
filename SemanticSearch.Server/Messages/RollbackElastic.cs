namespace SemanticSearch.Server.Messages
{
    public class RollbackElastic : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
