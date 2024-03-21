namespace SemanticSearch.Server.Models
{
    public class VertexProperties
    {
        /// <summary>
        /// Object representing the properties that each vertex in the graph database had to have.
        /// </summary>
        public required string Id { get; set; }
        public required string CreationDate { get; set; } // Creation Date is used as partition key. Can be changed in the future.
    }
}
