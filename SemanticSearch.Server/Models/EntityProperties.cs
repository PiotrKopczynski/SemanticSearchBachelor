namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// Object representing the properties on a graph entity that is not a document,
    /// For example business, location, tag, etc.
    /// </summary>
    public class EntityProperties
    {
        public required string Id { get; set; }
        public required string CreationDate { get; set; } // Creation Date is used as partition key. Can be changed in the future.
    }
}
