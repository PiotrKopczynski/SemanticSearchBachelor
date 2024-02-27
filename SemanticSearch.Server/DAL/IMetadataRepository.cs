using Gremlin.Net.Driver;

namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        Task CreateVertex(string label, Dictionary<string, object> properties);
        //Task<bool> VertexExistsByIdAndLabel(object id, string label);
        // Include the label for query efficiency
        Task<ResultSet<dynamic>?> CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId);
        Task<ResultSet<dynamic>?> SearchEntitiesById(string label, string? searchString);
    }
}
