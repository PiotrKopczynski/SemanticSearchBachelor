namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        Task<bool> CreateVertex(string label, Dictionary<string, object> properties);
        // Include the label for query efficiency
        Task<bool> CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexIdstring);
        Task<List<string>> GetAllEntityNames(string label, string nameProperty);
    }
}
