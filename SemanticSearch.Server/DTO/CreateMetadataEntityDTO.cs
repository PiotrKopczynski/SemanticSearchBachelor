using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DTO
{
    /// <summary>
    /// A class defining the Data Transfer Object received from the fronend for creating a new entity in the graph database.
    /// </summary>
    public class CreateMetadataEntityDTO
    {
        public required string EntityLabel { get; set; }
        public required string EntityName { get; set; }
        public List<ParentEdge>? ParentEdges { get; set; }
        public List<ChildEdge>? ChildEdges { get; set; }
    }
}
