namespace SemanticSearch.Server.DTO
{
    public class MetadataEntityDTO
    {
        public required string EntityLabel { get; set; }
        public required Dictionary<string, object?> EntityProperties { get; set; }
        public List<Dictionary<string, string>>? EntityEdges { get; set; }
    }
}
