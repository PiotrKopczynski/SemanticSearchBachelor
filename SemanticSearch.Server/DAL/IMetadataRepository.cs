using Gremlin.Net.Driver;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface IMetadataRepository
    {
        /// <summary>
        /// Function for creating a vertex and the corresponding edges. This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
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
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task CreateEdge(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2);
        /// <summary>
        /// Function for creating a node representing a user group. The <paramref name="groupId"/> is the ID of the usergroup 
        /// defined in Azure AD that the authenticated user is part of. The groupId can be retrieved from the claims that are included
        /// in the identity token. <paramref name="groupName"/> is a descriptive name of the group. <paramref name="businesses"/> is a string
        /// array that contains the names of the business vertexes that define which businesses the documents(resulting from a search) can be related to
        /// for this user group. If the businesses contain only "all", it means that this is the admin role and has access to all documents. Furthermore, if
        /// the businesses contain only "none", then the user will only be able to view documents that are not related to any businesses.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task CreateUserGroup(string groupId, string groupName, List<string> businessIds);
        /// <summary>
        /// Function for deleting a vertex. There is no way to check the gremlin response for whether a vertex was deleted at all
        /// in the case where a vertex with the given id does not exist.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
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
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task DeleteEdges(string vertexLabel1, string vertexId1, string vertexLabel2, string vertexId2);
        /// <summary>
        /// Function for getting all properties of a single vertex. This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON with the example format:
        /// {"id": "idValue","label": "labelValue","property1":"property1Value","property2":"property2Value"}
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<Dictionary<string, object>?> GetEntityProperties(string id, string label);
        /// <summary>
        /// Function for retrieving the id's of the business nodes that the user has permission to filter upon.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that contains an array of id's.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetUserGroupPermissions(string groupId);
        /// <summary>
        /// Function for retrieving the id's of locations related to a specific business.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that contains an array of id's.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetLocationsRelatedToBusinessIds(string businessId);
        /// <summary>
        /// Function for retrieving the id's and names of locations related to a specific business.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that contains an array of id's and names of the form [{"id": "exampleId","name": "exampleName"}].
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetLocationsRelatedToBusinessIdsAndNames(string businessId);
        /// <summary>
        /// Function for getting the label and id and name of all vertexes that have a connection to the given vertex.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON where each element contains the <paramref name="label"/> and <paramref name="id"/> as key and value pairs in the format:
        /// [{"ChildEdgesProperties": [{"label": "childLabel1","id": "childId1","name": "childName1"}, ...],
        /// "ParentEdgesProperties": [{"label": "parentLabel1","id": "parentId1","name": "parentName1"}, ...]}]
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetAdjacentVertexProperties(string id, string label);
        /// <summary>
        /// Function for checking the existence of a vertex with a <paramref name="label"/> and <paramref name="propertyName"/> 
        /// that has a value of <paramref name="propertyValue"/>.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<bool> VertexExistsByPropertyAndLabel(string propertyName, string propertyValue, string label);
        /// <summary>
        /// Function for searching for the names of each existing vertices for the given <paramref name="label"/>.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet where each element contains the id and name of each existing vertex for the given label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> SearchEntityNames(string label, string? searchString);
        /// <summary>
        /// Function for retrieving the name property of a vertex with a given label and id. The id property is included in the result.
        /// Note that vertices with the document label do not have this property.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet of the form: [{"id": "exampleId","name": "exampleName"}].
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> GetEntityNameAndId(string label, string id);
        /// <summary>
        /// Function for getting all unique labels in the graph that contain the <paramref name="searchString"/>.
        /// This method assumes that the input has been validated.
        /// This method will not include the document label in the result.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array of the form [{"id": "exampleId","name": "exampleName"}].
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
        /// 
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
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
        /// Function that sets the properties of a vertex to the ones listed in <paramref name="properties"/>. If 
        /// the property does not exist, it will be added to the vertex. If the vertex does not exist, no changes will be done
        /// in the database and no error will be returned. The <paramref name="updateDocumentTimestamp"/> parameter specifies 
        /// if the lastUpdatedTimestamp property of a document needs to be updated. Note that this method does not return anything
        /// so there is no way of checking if the vertex that was to be updated actually exists from this method alone.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task SetEntityProperties(string label, string id, Dictionary<string, object> properties);
        /// <summary>
        /// Function that retrieves a list of ids resulting from applying the search filters in the input.
        /// This method assumes that the input has been validated.
        /// Note that the below list is not a complete list of exceptions and that there are exceptions that could potentially
        /// be thrown in the <see cref="Services.GremlinService.ExecuteGremlinQueryAsync"/> method.
        /// </summary>
        /// <returns>
        /// A gremlin ResultSet that is a JSON array where each element is a string representing a label.
        /// </returns>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        /// <exception cref="AuthenticationException"></exception>
        /// <exception cref="TimeoutException"></exception>
        Task<ResultSet<dynamic>?> FilterSearch(string label, List<VertexIdentificator>? relatedVertices, string? fromDate, string? toDate,
            Dictionary<string, object?>? documentPropertyFilters, List<string>? tagIds);
    }
}
