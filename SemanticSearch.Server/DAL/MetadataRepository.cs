
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Exceptions;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Services;
using System.Collections;
using System.Text.Json;

namespace SemanticSearch.Server.DAL
{
    public class MetadataRepository : IMetadataRepository
    {
        IGremlinService _gremlinService;

        public MetadataRepository(IGremlinService gremlinService)
        {
            _gremlinService = gremlinService;
        }

        public async Task CreateVertex(string label, object properties)
            //TODO: Maybe make the method return an error if the vertex exists.
        {
            label = char.ToLowerInvariant(label[0]) + label[1..]; // Make sure the label starts with a lower case character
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

        public async Task DeleteEdges(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2)
        {
            string query = $"g.V().hasLabel('{vertexLabel1}').has('id', '{vertexId1}').bothE().where(otherV().hasLabel('{vertexLabel2}').has('id', '{vertexId2}')).drop()";
            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<Dictionary<string, object>?> GetEntityProperties(string id, string label)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').valueMap(true)";
            var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
            if (result != null)
            {
                var vertexProperties = result.First();
                var flattenedProperties = new Dictionary<string, object>();
                foreach (var property in vertexProperties) // Flatten properties such that they are not returned in the form of an array.
                {
                    var value = property.Value;
                    if (value is IEnumerable enumerableValue && value is not string) // Check that the property value is IEnumerable and that it is not a normal string.
                    {
                        value = enumerableValue.Cast<object>().FirstOrDefault();
                    }
                    flattenedProperties[property.Key] = value;
                }
                return flattenedProperties;
            }  
            return null;
        }

        public async Task<ResultSet<dynamic>?> GetAdjacentVertexLabelAndId(string id, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}').bothE().otherV().project('label', 'id', 'name')" +
                $".by(label()).by(id()).by(coalesce(values('name'), constant('N/A')))";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }
      
        public async Task<bool> VertexExistsByPropertyAndLabel(string propertyName, string propertyValue, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('{propertyName}', '{propertyValue}')";
            var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
            return (result == null || result.FirstOrDefault() == null) ? false : true;
        }

        public async Task<ResultSet<dynamic>?> SearchEntityNames(string label, string? searchString)
        {
            string query = $"g.V().hasLabel('{label}').has('name', containing('{searchString}')).project('id', 'name').by('id').by('name')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString)
        {
            string query = $"g.V().label().is(containing('{searchString}')).is(neq('document')).dedup()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetIdByLabelAndProperty(string label, string propertyName, string propertyValue) 
        {
            string query = $"g.V().hasLabel('{label}').has('{propertyName}', '{propertyValue}').id()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task SetEntityProperties(string label, string id, bool updateDocumentTimestamp, Dictionary<string, object> properties)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}')";
            // Update the lastUpdatedTimestamp of the document
            if (label == "document" && updateDocumentTimestamp)
            {
                query += $".property('lastUpdatedTimestamp', '{DateTime.UtcNow.ToString("o")}')";
            }
            foreach (KeyValuePair<string, object> property in properties)
            {
                string propertyName = property.Key;
                // Set the first letter of the property name to lowercase
                propertyName = char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
                var propertyValue = property.Value;
                if (propertyValue is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.String)
                {
                    propertyValue = jsonElement.GetString()?.ToLowerInvariant();
                }
                query += $".property('{propertyName}', '{propertyValue}')";
            }
            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }
    }
}
