
using Elastic.Clients.Elasticsearch.Graph;
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Exceptions;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using System.Collections;
using System.Reflection;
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

            // Set the types of vertices which are used for more efficient search on vertices other than documents.
            if (label != "document")
            {
                if (label.Contains("Tag"))
                {
                    query += ".property('vertexType','tag')";
                }
                else
                {
                    query += ".property('vertexType','other')";
                }
            }

            // Add each property to the query string
            foreach (var property in properties.GetType().GetProperties())
            {
                string propertyName = property.Name;
                propertyName = Char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
                object? propertyValue = property.GetValue(properties);
                if (propertyValue is string stringValue)
                {
                    propertyValue = stringValue.Replace("'", "\\'"); // Apostrophes are used in the gremlin syntax.
                }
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

            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task CreateUserGroup(string groupId, string groupName, List<string> businessIds)
        {
            // Here we create the roles with the same partition key as they will likely be queried upon together.
            string query = $"g.addV('userGroup').property('id','{groupId}').property('name','{groupName}').property('creationDate','00-00')";

            // Add each property to the query string
            foreach (string business in businessIds)
            {
                query += $".property('businessIds', '{business}')";
            }

            await _gremlinService.ExecuteGremlinQueryAsync(query);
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
            if (result != null && result.Count != 0)
            {
                var vertexProperties = result.First();
                var flattenedProperties = new Dictionary<string, object>();
                foreach (var property in vertexProperties) // Flatten properties such that they are not returned in the form of an array.
                {
                    var value = property.Value;
                    if (value is string && value == "document") { continue; } // Do not include the label for documents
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

        public async Task<ResultSet<dynamic>?> GetUserGroupPermissions(string groupId)
        {
            string query = $"g.V().hasLabel('userGroup').has('id', '{groupId}').values('businessIds')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetLocationsRelatedToBusinessIds(string businessId)
        {
            string query = $"g.V().hasLabel('business').has('id', '{businessId}').out().hasLabel('location').values('id')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetLocationsRelatedToBusinessIdsAndNames(string businessId)
        {
            string query = $"g.V().hasLabel('business').has('id', '{businessId}').out().hasLabel('location').project('id', 'name').by('id').by('name')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetAdjacentVertexProperties(string id, string label)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}')" +
            $".project('ChildEdgesProperties', 'ParentEdgesProperties')" +
            $".by(outE().otherV().project('label', 'id', 'name').by(label()).by(id()).by(coalesce(values('name'), constant('N/A'))).fold())" +
            $".by(inE().otherV().project('label', 'id', 'name').by(label()).by(id()).by(coalesce(values('name'), constant('N/A'))).fold())";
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

        public async Task<ResultSet<dynamic>?> GetEntityNameAndId(string label, string id)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}').project('id', 'name').by('id').by('name')";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString)
        {
            string query = $"g.V().has('vertexType').label().is(containing('{searchString}')).dedup()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task<ResultSet<dynamic>?> GetIdByLabelAndProperty(string label, string propertyName, string propertyValue) 
        {
            string query = $"g.V().hasLabel('{label}').has('{propertyName}', '{propertyValue}').id()";
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public async Task SetEntityProperties(string label, string id, Dictionary<string, object> properties)
        {
            string query = $"g.V().hasLabel('{label}').has('id', '{id}')";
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

        public async Task<ResultSet<dynamic>?> FilterSearch(string label, List<VertexIdentificator>? relatedVertices, string? fromDate, string? toDate, 
            Dictionary<string, object?>? documentPropertyFilters, List<string>? tagIds)
            /* TODO: this method filters wrong on related vertices. Instead of having to have a relationship to each of the vertices,
             a document is included if it has a relation to at least one. In addition have to check in related vertices and remove
            a business if one of the location filters is already related to that business.
             Use this structure to fix this: g.V().hasLabel('location').has('id', '13e792c4-17b0-4a75-bc66-9027b74360d1').out().hasLabel('document').has('property', 'value').dedup().store('a').
            V().hasLabel('business').has('id', '0e399535-c640-41e3-86da-a8bf9984b24f').out().hasLabel('document').has('property', 'value').dedup().where(within('a')).values('id')*/
        {
            /*g.V().hasLabel('documentTag').has('id', '1c984748-677b-4203-a44a-e3e7eaeaf759').in().hasLabel('document').dedup().store('a').
  V().hasLabel('documentTag').has('id', '32047837-87d9-43cb-a10e-6211550479b6').in().hasLabel('document').dedup().where(within('a')).values('id')*/
            string query;
            // First handle the case where tagIds is the only filter. This should be done in a more efficient query
            if ((relatedVertices == null || relatedVertices.Count == 0) && string.IsNullOrEmpty(fromDate) 
                && string.IsNullOrEmpty(toDate) && (documentPropertyFilters == null || documentPropertyFilters.Count == 0)
                && tagIds != null && tagIds.Count > 0)
            {
                // Check if there's only one tagId
                if (tagIds.Count == 1)
                {
                    query = $"g.V().has('vertexType', 'tag').has('id', '{tagIds[0]}').in().values('id')";
                }
                else
                {
                    string whereClause = "";
                    query = "g";
                    for (int i = 0; i < tagIds.Count; i++)
                    {
                        // Add to the query
                        query += $".V().hasLabel('documentTag').has('id', '{tagIds[i]}').in().dedup()";



                        // If it's not the last Id, add to the query
                        if (i < tagIds.Count - 1)
                        {
                            query += $".store('{i}')";
                            whereClause += $".where(within('{i}'))";
                        }
                        else
                        {
                            query += whereClause + ".values('id')";
                        }
                    }
                }
                return await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            string dateFilter = "";
            string propertyFilters = "";
            string tagFilters = "";
            if (fromDate != null && toDate != null)
            {
                dateFilter = $".has('creationTimestamp', between('{fromDate}', '{toDate}'))"; // Add date filter
            }
            if (documentPropertyFilters != null) // Dont need to check Count > 0 here
            {
                foreach (var documentPropertyFilter in documentPropertyFilters)
                {
                    if (documentPropertyFilter.Key == "title")
                    {
                        // This property string, does not need an exact match to a value in the database. Instead a property value in the database needs to contain it.
                        propertyFilters += $".has('{documentPropertyFilter.Key}', containing('{documentPropertyFilter.Value}'))"; 
                    }
                    else
                    {
                        propertyFilters += $".has('{documentPropertyFilter.Key}', '{documentPropertyFilter.Value}')"; // Add property filters
                    }
                }
            }
            if (tagIds?.Count > 0)
            {
                tagFilters += "out().or(";
                foreach (string tagId in tagIds)
                {
                    tagFilters += $"hasLabel('{label}Tag').has('id', '{tagId}')"; // Add tag filters
                }
                tagFilters += $")";
            }
            if (relatedVertices?.Count > 0)
            {
                if (tagFilters != "")
                {
                    tagFilters = "." + tagFilters;
                }
                string relatedVerticesString = $".or(";
                foreach (VertexIdentificator vertexIdentificator in relatedVertices) // relatedVertices is a List of lists that contain the label and id of the vertex.
                {
                    relatedVerticesString += $"hasLabel('{vertexIdentificator.Label}').has('id', '{vertexIdentificator.Id}'),";
                }
                relatedVerticesString += ")";
                
                query = $"g.V(){relatedVerticesString}.repeat(out()).until(hasLabel('document'){propertyFilters}{dateFilter}{tagFilters}).values('id')";
            }
            else
            {
                if (!string.IsNullOrEmpty(tagFilters)) { tagFilters = ".where(" + tagFilters + ")"; }
                query = $"g.V().hasLabel('{label}'){propertyFilters}{dateFilter}{tagFilters}.values('id').range(0, 1000)";
            }
            return await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        // Below are some working queries I used to base the logic above off of.
        /*g.V().or(hasLabel('location').has('id', '04dd4bb3-914b-46b5-a8fa-6e14f93c1055'), hasLabel('business').has('id', '0e399535-c640-41e3-86da-a8bf9984b24f'))
        .repeat(out ()).until(hasLabel('document').has('isTextDocument', 'False').out().hasLabel('documentTag').has('id', '1c984748-677b-4203-a44a-e3e7eaeaf759'))
        .values('id')*/
        /*g.V().or(hasLabel('location').has('id', '04dd4bb3-914b-46b5-a8fa-6e14f93c1055'), hasLabel('business').has('id', '0e399535-c640-41e3-86da-a8bf9984b24f'),)
        .repeat(out()).until(hasLabel('document').has('isTextDocument', 'False').out().or(hasLabel('documentTag').has('id', '1c984748-677b-4203-a44a-e3e7eaeaf759')))
        .values('id')
        g.V().hasLabel('document').has('isTextDocument', 'False').where(out().or(hasLabel('documentTag').has('id', '1c984748-677b-4203-a44a-e3e7eaeaf759'),)).values('id')*/
    }
}
