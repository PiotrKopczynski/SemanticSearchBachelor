
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Services;
using System.Reflection.Emit;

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

        public async Task CreateVertex(string label, Dictionary<string, object?> properties)
            // Function: Create a vertex in the graph database. Inserting a vertex with an id that
            // already exists, will not yield an error. An overwrite of the existing vertex will happen instead.
        {
            // Check that properties contain the id
            if (!properties.ContainsKey("id"))
            {
                throw new KeyNotFoundException("[MetadataRepository] The properties given as input in the CreateVertex method do not contain the id property.");
            }
            var query = $"g.addV('{label}')";
            // Add each property to the query string
            foreach (var property in properties)
            {
                query += $".property('{property.Key}','{property.Value}')";
            }

            // Add the current date as the partition key
            DateTime currentDateTime = DateTime.UtcNow;
            string creationDate = currentDateTime.ToString("yyyy-MM-dd HH:00");

            query += $".property('creationDate','{creationDate}')";

            try
            {
                await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null for the provided dictionary of properties: {properties} to CreateVertex." +
                    " Error message: {Message}", properties, e.Message);
                throw;
            }
            catch (KeyNotFoundException e)
            {
                _logger.LogError("[MetadataRepository] The provided dictionary of properties: {properties} to CreateVertex is missing the id property." +
                    " Error message: {Message}", properties, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method returned an exception inside of CreateVertex when trying to insert " +
                    "a vertex with the label: {label}, properties {properties}. Error message: {Message}", label, properties, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of CreateVertex for label: {label}, properties {properties} " +
                    "returned a result containing an error: {Message}", label, properties, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] CreateVertex method ran into an unknown exception for label: {label}, properties {properties}. " +
                    "Error message {Message}", label, properties,e.Message);
                throw;
            }   
        }

        public async Task DeleteVertex(string id, string label)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').drop()";
            try
            {
                await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null in DeleteVertex for id: {id}, label: {label}." +
                    " Error message: {Message}", id, label, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method returned an exception inside of DeleteVertex when trying to insert " +
                    "a vertex with the id {id}, label: {label}. Error message: {Message}", id, label, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of DeleteVertex for id: {id}, label: {label}" +
                    " returned a result containing an error: {Message}", id, label, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] DeleteVertex method ran into an unknown exception for label: {label}, id {id}. " +
                    "Error message {Message}", id, label, e.Message);
                throw;
            }
        }
 
        public async Task<ResultSet<dynamic>?> GetEntityProperties(string id, string label)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').valueMap(true)";
            try
            {
                return await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (Exception)
            {
                // TODO: Decide error handling
                throw;
            }
        }

        public async Task<ResultSet<dynamic>?> GetAdjacentVertexLabelAndId(string id, string label)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').bothE().otherV().project('label', 'id').by(id()).by(label())";
            try
            {
                return await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (Exception)
            {
                // TODO: Decide error handling
                throw;
            }
        }

        public async Task AddVertexProperty(string id, string label, string propertyName, string propertyValue)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').properties('{propertyName}', '{propertyValue}')";
            try
            {
                await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (Exception)
            {
                // TODO: Decide error handling
                throw;
            }
        }

        public async Task DeleteVertexProperty(string id, string label, string propertyName)
        {
            var query = $"g.V().hasLabel('{label}').has('id', '{id}').properties('{propertyName}').drop()";
            try
            {
                await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (Exception)
            {
                // TODO: Decide error handling
                throw;
            }
        }
      
        public async Task<bool> VertexExistsByIdAndLabel(string id, string label)
            // Function checks whether the vertex with the given label and id exists. 
            // The function includes label for better query performance.
        {
            try
            {
                var query = $"g.V('{label}').has('id', '{id}')";
                var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
                return (result == null || result.FirstOrDefault() == null) ? false : true;
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null in VertexExistsByIdAndLabel for id: {id}, label: {label}." +
                    " Error message: {Message}", id, label, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method returned an exception inside of VertexExistsByIdAndLabel when trying to insert " +
                    "a vertex with the id {id}, label: {label}. Error message: {Message}", id, label, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of VertexExistsByIdAndLabel for id: {id}, label: {label}" +
                    " returned a result containing an error: {Message}", id, label, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] VertexExistsByIdAndLabel method ran into an unknown exception for id: {id}, label {label}. " +
                    "Error message {Message}", id, label,  e.Message);
                throw;
            }
        }

        public async Task CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId)
        // Function: Creates an edge between the given vertices. The edge label is set automatically based on the label of the destination vertex.
        // In this method, the vertex label is included for more efficient lookup. If the query did not execute but the database
        // did not return an error, the returned result set will be empty.
        {
            // Create the edgeLabel based on the label of the source vertex. Possibly change this in the future so the edge can have a custom name.
            string edgeLabel = string.Concat("has", toVertexLabel.First().ToString().ToUpper(), toVertexLabel.AsSpan(1));
            
            var query = $"g.V().hasLabel('{fromVertexLabel}').has('id','{fromVertexId}').as('source')" +
                $".V().hasLabel('{toVertexLabel}').has('id', '{toVertexId}').as('target')" +
                $".select('source').addE('{edgeLabel}').to(select('target'))";
            
            try
            {
                var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null in CreateEdge for the provided " +
                    "fromVertexLabel: {fromVertexLabel}, fromVertexId {fromVertexId}, toVertexLabel: {toVertexLabel}, toVertexId {toVertexId}" +
                    ". Error message: {Message}", fromVertexLabel, fromVertexId, toVertexLabel, toVertexId, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of CreateEdge returned a result containing an error: {Message}" +
                    " for fromVertexLabel: {fromVertexLabel}, fromVertexId {fromVertexId}, toVertexLabel: {toVertexLabel}, toVertexId {toVertexId}",
                    fromVertexLabel, fromVertexId, toVertexLabel, toVertexId, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method returned an exception inside of CreateEdge when trying to create an edge given " +
                    "fromVertexLabel: {fromVertexLabel}, fromVertexId {fromVertexId}, toVertexLabel: {toVertexLabel}, toVertexId {toVertexId}" +
                    ". Error message: {Message}", fromVertexLabel, fromVertexId, toVertexLabel, toVertexId, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] CreateEdge method ran into an unknown exception for " +
                    "fromVertexLabel: {fromVertexLabel}, fromVertexId {fromVertexId}, toVertexLabel: {toVertexLabel}, toVertexId {toVertexId}. " +
                    "Error message {Message}", fromVertexLabel, fromVertexId, toVertexLabel, toVertexId, e.Message);
                throw;
            }
        }

        public async Task<ResultSet<dynamic>?> SearchEntitiesById(string label, string? searchString)
        {
            // The following search is case-sensitive
            var query = $"g.V().hasLabel('{label}').has('id', containing('{searchString}')).values('id')";
            try
            {
                return await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null in SearchEntitiesById for the provided " +
                    "label: {label}, searchString: {searchString}. Error message: {Message}", label, searchString, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of SearchEntitiesById returned a result containing an error: {Message}" +
                    " for label: {label}, searchString: {searchString}.", label, searchString, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method failed inside of SearchEntitiesById when trying to retrieve " +
                    "vertices with the label: {label}, and containing the searchString: {searchString} inside of the id property." +
                    " Error message: {Message}", label, searchString, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] SearchEntitiesById method ran into an unknown exception for label: {label}, searchString: {searchString}." +
                    " Error message {Message}", label, searchString, e.Message);
                throw;
            }
        }

        public async Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString)
        {
            // The following search is case-sensitive
            var query = $"g.V().hasLabel(containing('{searchString}')).label().dedup()";
            try
            {
                return await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (InvalidOperationException e)
            {
                _logger.LogError("[MetadataRepository] The query result is unexpectedly null in SearchEntityLabels for the provided " +
                    "searchString: {searchString}. Error message: {Message}", searchString, e.Message);
                throw;
            }
            catch (GremlinQueryExecutionException e)
            {
                _logger.LogError("[MetadataRepository] The execution of the ExecuteGremlinQueryAsync inside of SearchEntityLabels returned a result containing an error: {Message}" +
                    " for searchString: {searchString}.", searchString, e.Message);
                throw;
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method failed inside of SearchEntityLabels when trying to retrieve " +
                    "vertices containing the searchString: {searchString} inside of the id property." +
                    " Error message: {Message}", searchString, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] SearchEntityLabels method ran into an unknown exception for searchString: {searchString}." +
                    " Error message {Message}", searchString, e.Message);
                throw;
            }
        }
    }
}
