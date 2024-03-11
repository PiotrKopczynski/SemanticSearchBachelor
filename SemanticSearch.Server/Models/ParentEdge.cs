namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Object representing the label and id of the vertex from which an edge will be created in the
    /// graph database.
    /// </summary>
    public class ParentEdge
    {
        public required string ParentLabel { get; set; }
        public required string ParentId { get; set; }
    }
}
