namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Object representing the label and id of the vertex to which an edge will be created in the
    /// graph database.
    /// </summary>
    public class ChildEdge
    {
        public required string ChildLabel { get; set; }
        public required string ChildId { get; set; }
    }
}
