namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Object representing the information necessary to identify a vertex.
    /// </summary>
    public class VertexIdentificator
    {
        public required string Label { get; set; }
        public required string Id { get; set; }
    }
}
