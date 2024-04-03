using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command for updating a document in Gremlin
    /// </summary>
    public class UpdateInGremlin : ICommand
    {
        public required string DocumentId { get; set; }
        public required string PreviousVersionId { get; set; }
        public required string CreationTimeStamp { get; set; }
    }
}
