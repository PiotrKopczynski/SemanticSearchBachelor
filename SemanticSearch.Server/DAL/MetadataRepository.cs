
using Gremlin.Net.Driver;
using Gremlin.Net.Driver.Exceptions;
using Microsoft.AspNetCore.Http.HttpResults;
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

        public async Task CreateVertex(string label, Dictionary<string, object> properties)
        {
            try // Check if the vertex already exists
            {
                var id = properties["id"];
                if (await VertexExistsByIdAndLabel(id, label))
                {       
                    throw new InvalidDataException("[MetadataRepository] CreateVertex tried to create a vertex with an id that already exists.");
                }
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method failed inside the FindVertex. Error message: {Message}", e.Message);
                throw;
            }
            catch (InvalidDataException) 
            {
                _logger.LogError("[MetadataRepository] CreateVertex tried to create a vertex with an id that already exists.");
                throw;
            }
            try
            {
                var query = $"g.addV('{label}')";
                foreach (var property in properties)
                {
                    query += $".property('{property.Key}','{property.Value}')";
                }

                // Add the necessary partition key
                DateTime currentDateTime = DateTime.UtcNow;
                string creationDate = currentDateTime.ToString("yyyy-MM-dd HH:00");
                query += $".property('creationDate','{creationDate}')";


                await _gremlinService.ExecuteGremlinQueryAsync(query);
            }
            catch (KeyNotFoundException e)
            {
                _logger.LogError("[MetadataRepository] The provided dictionary of properties: {properties} is missing the id property." +
                    " Error message: {Message}", properties, e.Message);
                throw new KeyNotFoundException("The incoming properties lack the id", e);
            }
            catch (ResponseException e)
            {
                _logger.LogError("[MetadataRepository] The ExecuteGremlinQueryAsync method failed when trying to insert " +
                    "a vertex with the label: {label}, properties {properties} . Error message: {Message}", label, properties, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[MetadataRepository] CreateVertex method ran into an unknown exception. Error message {Message}", e.Message);
                throw;
            }
           
        }

        public async Task<bool> VertexExistsByIdAndLabel(object id, string label)
            // Include label for better query performance
        {
            var query = $"g.V('{label}').has('id', '{id}')";
            var result = await _gremlinService.ExecuteGremlinQueryAsync(query);
            return (result == null || result.FirstOrDefault() == null) ? false : true;
        }

        public async Task CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId, string edgeLabel)
        // In this method, the vertex label is included for more efficient lookup
        {
            var query = $"g.V('{fromVertexLabel}').has('id','{fromVertexId}').as('source')" +
                $".V('{toVertexLabel}').has('{toVertexId}', '{toVertexId}').as('target')" +
                $".select('source').addE('{edgeLabel}').to(select('target'))";

            await _gremlinService.ExecuteGremlinQueryAsync(query);
        }

        public Task<List<string>> GetAllEntityNames(string label, string nameProperty)
        {
            throw new NotImplementedException();
        }
    }
}
