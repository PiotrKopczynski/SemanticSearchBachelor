
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Exceptions;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class MetadataRepository : IMetadataRepository
    {
        IGremlinService _gremlinService;
        ILogger<MetadataRepository> _logger;  // TODO: Maybe remove logger

        public MetadataRepository(IGremlinService gremlinService,
            ILogger<MetadataRepository> logger)
        {
            _gremlinService = gremlinService;
            _logger = logger;
        }

        public async Task CreateVertex(string label, object properties)
            //TODO: Maybe make the method return an error if the vertex exists.
        {
            label = label.ToLower(); // Make sure the label name is in lower case

            string query = $"g.addV('{label}')";

            // Add each property to the query string
            foreach (var property in properties.GetType().GetProperties())
            {
                string propertyName = property.Name;
                propertyName = Char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
                object? propertyValue = property.GetValue(properties);
                // Choose how to insert the value based on datatype
                var propertyValueString = propertyValue switch
                {
                    null => "''",
                    _ => $"'{propertyValue}'"
                };

                query += $".property('{propertyName}',{propertyValueString})";
            }

            await _gremlinService.ExecuteGremlinQueryAsync(query);  
        }

        public async Task CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId)
        {
            // Create the edgeLabel based on the label of the source vertex. Possibly change this in the future so the edge can have a custom name.
            string edgeLabel = string.Concat("has", toVertexLabel.First().ToString().ToUpper(), toVertexLabel.AsSpan(1));

            string query = $"g.V().hasLabel('{fromVertexLabel}').has('id','{fromVertexId}').as('source')" +
                $".V().hasLabel('{toVertexLabel}').has('id', '{toVertexId}').as('target')" +
                $".select('source').addE('{edgeLabel}').to(select('target'))";

            var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task DeleteVertex(string id, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}').drop()";
            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task DeleteEdge(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2)
        {
            string query = $"g.V().hasLabel('{vertexLabel1}').has('id', '{vertexId1}').bothE().where(otherV().hasLabel('{vertexLabel2}').has('id', '{vertexId2}')).drop()";
            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetEntityProperties(string id, string label)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').valueMap(true)";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetAdjacentVertexLabelAndId(string id, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}').bothE().otherV().project('label', 'id').by(id()).by(label())";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }
      
        public async Task<bool> VertexExistsByIdAndLabel(string id, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}')";
            var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
            return (result == null || result.FirstOrDefault() == null) ? false : true;
        }

        public async Task<ResultSet<dynamic>?> SearchEntityIds(string label, string? searchString)
        {
            string query = $"g.V().hasLabel('{label}').has('id', containing('{searchString}')).values('id')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString)
        {
            string query = $"g.V().hasLabel(containing('{searchString}')).label().dedup()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetIdByLabelAndProperty(string label, string propertyName, string propertyValue) 
        {
            string query = $"g.V().hasLabel('{label}').has('{propertyName}', '{propertyValue}').id()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task SetEntityProperty(string label, string id, Dictionary<string, object> properties)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}')";
            foreach (KeyValuePair<string, object> property in properties)
            {
                query += $".property('{property.Key}', '{property.Value}')";
            }
            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }
    }
}
