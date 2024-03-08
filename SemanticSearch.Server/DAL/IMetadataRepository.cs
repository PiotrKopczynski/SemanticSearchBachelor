using Gremlin.Net.Driver;

namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        /// <summary>
        /// Function for creating a vertex and the corresponding edges. This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="KeyNotFoundException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task CreateVertex(string label, Dictionary<string, object?> properties);
        /// <summary>
        /// Function deleting a vertex. This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task DeleteVertex(string id, string label);
        /// <summary>
        /// Function for getting all properties of a single vertex. This method assumes that the input has been validated.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON with the example format:
        /// {"id": "idValue","label": "labelValue","property1": ["property1Value"],"property2": ["property2Value"]}
        /// </returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task<ResultSet<dynamic>?> GetEntityProperties(string id, string label);
        /// <summary>
        /// Function for getting the label and id of all vertexes that have a connection to the given vertex.
        /// This method assumes that the input has been validated.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON where each element contains the label and id as key and value pairs in the format:
        /// [{"label": "labelValue1","id": "id1"},{"label": "labelValue2","id": "id2"}]
        /// </returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task<ResultSet<dynamic>?> GetAdjacentVertexLabelAndId(string id, string label);
        /// <summary>
        /// Function for adding a property to a vertex. This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task AddVertexProperty(string id, string label, string propertyName, string propertyValue);
        /// <summary>
        /// Function for deleting a property from a vertex. This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task DeleteVertexProperty(string id, string label, string propertyName);
        /// <summary>
        /// Function for checking that the vertex with the given id and label exists.
        /// This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task<bool> VertexExistsByIdAndLabel(string id, string label);
        /// <summary>
        /// Function for creating an edge between two vertices that are identified by their ids and labels.
        /// This method assumes that the input has been validated.
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        Task CreateEdge(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId);
        /// <summary>
        /// Function for getting the the id of each existing vertex for the given label.
        /// This method assumes that the input has been validated.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element contains the id of each existing vertex for the given label.
        /// </returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>  
        Task<ResultSet<dynamic>?> SearchEntitiesById(string label, string? searchString);
        /// <summary>
        /// Function for getting all unique labels in the graph that contain the searchString.
        /// This method assumes that the input has been validated.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception> 
        Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString);        
    }
}
