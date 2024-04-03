namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command to signal that the update in Gremlin was successful
    /// </summary>
    public class UpdatedInGremlin : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
