namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Object representing the properties on a graph entity that is not a document,
    /// For example business, location, tag, etc.
    /// </summary>
    public class EntityProperties : VertexProperties
    {
        public required string Name { get; set; }
    }
}
