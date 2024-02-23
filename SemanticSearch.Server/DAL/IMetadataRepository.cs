namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        Task CreateVertex(string label, Dictionary<string, object> properties);
        // Include the label for query efficiency
        Task CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId, string edgeLabel);
        Task<List<string>> GetAllEntityNames(string label, string nameProperty);
    }
}
