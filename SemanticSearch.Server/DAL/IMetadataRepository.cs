using Gremlin.Net.Driver;

namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        /// <summary>
        /// Function for creating a vertex and the corresponding edges. This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task CreateVertex(string label, object properties);
        /// <summary>
        /// Function for creating an edge between two vertices that are identified by their ids and labels.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task CreateEdge(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2);
        /// <summary>
        /// Function for deleting a vertex.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task DeleteVertex(string id, string label);
        /// <summary>
        /// Function for deleting ALL edges between two vertices.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task DeleteEdge(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2);
        /// <summary>
        /// Function for getting all properties of a single vertex. This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON with the example format:
        /// {"id": "idValue","label": "labelValue","property1": ["property1Value"],"property2": ["property2Value"]}
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetEntityProperties(string id, string label);
        /// <summary>
        /// Function for getting the label and id of all vertexes that have a connection to the given vertex.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON where each element contains the <paramref name="label"/> and <paramref name="id"/> as key and value pairs in the format:
        /// [{"label": "labelValue1","id": "id1"},{"label": "labelValue2","id": "id2"}]
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetAdjacentVertexLabelAndId(string id, string label);
        /// <summary>
        /// Function for checking that the vertex with the given <paramref name="id"/> and <paramref name="label"/> exists.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<bool> VertexExistsByIdAndLabel(string id, string label);
        /// <summary>
        /// Function for searching for the ids of each existing vertex for the given <paramref name="label"/>.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element contains the id of each existing vertex for the given label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> SearchEntityIds(string label, string? searchString);
        /// <summary>
        /// Function for getting all unique labels in the graph that contain the <paramref name="searchString"/>.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> SearchEntityLabels(string? searchString);
        /// <summary>
        /// Function that retrieves the list of ids of entities with the given <paramref name="label"/>, and where <paramref name="propertyName"/> 
        /// has the value <paramref name="propertyValue"/>.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetIdByLabelAndProperty(string label, string propertyName, string propertyValue);
        /// <summary>
        /// Function that sets the <paramref name="propertyName"/> of a vertex to <paramref name="propertyValue"/>. If 
        /// the property does not exist, it will be added to the vertex. Note that this method does not return anything
        /// so there is no way of checking if the vertex that was to be updated actually exists.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that they are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task SetEntityProperty(string label, string id, Dictionary<string, object> properties);
    }
}
