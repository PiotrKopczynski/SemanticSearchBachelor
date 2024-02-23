
using Gremlin.Net.Driver;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class MetadataRepository : IMetadataRepository
    {
        IGremlinService _gremlinService;
        ILogger<MetadataRepository> _logger;    

        public MetadataRepository(IGremlinService gremlinService,
            ILogger<MetadataRepository> logger)
        {
            _gremlinService = gremlinService;
            _logger = logger;
        }

        public async Task<bool> CreateVertex(string label, Dictionary<string, object> properties)
        {
            var query = $"g.addV('{label}')";
            foreach (var property in properties)
            {
                query += $".property('{property.Key}','{property.Value}')";
            }
            var result = await _gremlinService.ExecuteGremlinQureyAsync(query);
            return (result == null) ? false : true;
        }

        public Task<bool> CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexIdstring)
        {
            throw new NotImplementedException();
        }

        public Task<List<string>> GetAllEntityNames(string label, string nameProperty)
        {
            throw new NotImplementedException();
        }
    }
}
