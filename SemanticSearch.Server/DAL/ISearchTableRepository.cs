using Elasticsearch.Net;
using Nest;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DAL
{
    public interface ISearchTableRepository
    {
        /// <summary>
        /// Function for searching the elasticsearch database using the <paramref name="searchString"/>. The method first filters the 
        /// results using the <paramref name="idList"/>. The search checks whether the whole <paramref name="searchString"/> is contained in the text. The returned
        /// result is paginated using the <paramref name="pageNumber"/> and <paramref name="pageSize"/> parameters. Below, some of the common elasticsearch exceptions are
        /// listed. Note that these exceptions are thrown by the <see cref="SearchAsync"/> method, and that this is not a complete list of
        /// exceptions, such that unexpected exceptions can happen.
        /// </summary>
        /// <returns>
        /// An <see cref="ISearchResponse"/>&lt;<see cref="SearchTableResult"/>&gt; object that contains information about the query execution and an array of the
        /// actual query results which exclude the stored text.
        /// </returns>
        /// <exception cref="ElasticsearchClientException">This is thrown when there's an issue related to the Elasticsearc client.</exception>
        /// <exception cref="ElasticsearchServerException">This is thrown when there's an issue related to the Elasticsearc server. 
        /// This could be due to a malformed query, an issue with the Elasticsearch server, etc.</exception>
        /// <exception cref="SerializationException">Thrown for issues with serializing the request or deserializing the response.</exception>
        /// <exception cref="TimeoutException">This is thrown when the client-side request to Elasticsearch times out.</exception>
        /// <exception cref="OperationCanceledException">This is thrown when the operation is canceled, typically due to a timeout.</exception>
        /// <exception cref="AuthenticationException">This is thrown when there's an issue with authentication.</exception>
        Task<ISearchResponse<SearchTableResult>?> Search(string? searchString, List<string> idList, int? pageNumber, int? pageSize);
        /// <summary>
        /// Function for searching the elasticsearch database using the <paramref name="searchString"/>. The method searches amongst documents listed in 
        /// <paramref name="idList"/>(only if this list is not null or empty), for ones where the text field is semantically similar to the <paramref name="searchString"/>. The returned
        /// result is paginated using the <paramref name="pageNumber"/> and <paramref name="pageSize"/> parameters. Below, some of the common elasticsearch exceptions are
        /// listed. Note that these exceptions are thrown by the <see cref="SearchAsync"/> method, and that this is not a complete list of
        /// exceptions, such that unexpected exceptions can happen.
        /// </summary>
        /// <returns>
        /// An <see cref="ISearchResponse"/>&lt;<see cref="SearchTableResult"/>&gt; object that contains information about the query execution and an array of the
        /// actual query results which exclude the stored text.
        /// </returns>
        /// <exception cref="ElasticsearchClientException">This is thrown when there's an issue related to the Elasticsearc client.</exception>
        /// <exception cref="ElasticsearchServerException">This is thrown when there's an issue related to the Elasticsearc server. 
        /// This could be due to a malformed query, an issue with the Elasticsearch server, etc.</exception>
        /// <exception cref="SerializationException">Thrown for issues with serializing the request or deserializing the response.</exception>
        /// <exception cref="TimeoutException">This is thrown when the client-side request to Elasticsearch times out.</exception>
        /// <exception cref="OperationCanceledException">This is thrown when the operation is canceled, typically due to a timeout.</exception>
        /// <exception cref="AuthenticationException">This is thrown when there's an issue with authentication.</exception>
        Task<StringResponse?> SemanticSearch(string? searchString, List<string> idList, int? pageNumber, int? pageSize);
        /// <summary>
        /// Function for adding a <see cref="SearchTable"/> object to the index. Below, some of the common elasticsearch exceptions are
        /// listed. Note that these exceptions are thrown by the <see cref="IndexAsync"/> method, and that there is not a complete list of
        /// exceptions, such that unexpected exceptions can happen.
        /// </summary>
        /// <returns>
        /// A <see cref="IndexResponse"/> object that contains information about the query execution.
        /// </returns>
        /// <exception cref="ElasticsearchClientException">This is thrown when there's an issue related to the Elasticsearc client.</exception>
        /// <exception cref="ElasticsearchServerException">This is thrown when there's an issue related to the Elasticsearc server. 
        /// This could be due to a malformed query, an issue with the Elasticsearch server, etc.</exception>
        /// <exception cref="SerializationException">Thrown for issues with serializing the request or deserializing the response.</exception>
        /// <exception cref="TimeoutException">This is thrown when the client-side request to Elasticsearch times out.</exception>
        /// <exception cref="OperationCanceledException">This is thrown when the operation is canceled, typically due to a timeout.</exception>
        /// <exception cref="AuthenticationException">This is thrown when there's an issue with authentication.</exception>
        Task<IndexResponse> AddSearchTable(SearchTable searchTable);
        /// <summary>
        /// Function for deleting a <see cref="SearchTable"/> object from the index. Below, some of the common elasticsearch exceptions are
        /// listed. Note that these exceptions are thrown by the <see cref="DeleteAsync"/> method, and that this is not a complete list of
        /// exceptions, such that unexpected exceptions can happen.
        /// </summary>
        /// <returns>
        /// A <see cref="DeleteResponse"/> object that contains information about the query execution.
        /// </returns>
        /// <exception cref="ElasticsearchClientException">This is thrown when there's an issue related to the Elasticsearc client.</exception>
        /// <exception cref="ElasticsearchServerException">This is thrown when there's an issue related to the Elasticsearc server. 
        /// This could be due to a malformed query, an issue with the Elasticsearch server, etc.</exception>
        /// <exception cref="SerializationException">Thrown for issues with serializing the request or deserializing the response.</exception>
        /// <exception cref="TimeoutException">This is thrown when the client-side request to Elasticsearch times out.</exception>
        /// <exception cref="OperationCanceledException">This is thrown when the operation is canceled, typically due to a timeout.</exception>
        /// <exception cref="AuthenticationException">This is thrown when there's an issue with authentication.</exception>
        Task<DeleteResponse> DeleteSearchTable(string id);
        /// <summary>
        /// Function for updating a <see cref="SearchTable"/> object in the index. The method does not update the whole object
        /// but a specific property of that object given by <paramref name="propertyName"/>. Below, some of the common elasticsearch exceptions are
        /// listed. Note that these exceptions are thrown by the <see cref="UpdateAsync"/> method, and that this is not a complete list of
        /// exceptions, such that unexpected exceptions can happen.
        /// </summary>
        /// <returns>
        /// A <see cref="DeleteResponse"/> object that contains information about the query execution.
        /// </returns>
        /// <exception cref="ElasticsearchClientException">This is thrown when there's an issue related to the Elasticsearc client.</exception>
        /// <exception cref="ElasticsearchServerException">This is thrown when there's an issue related to the Elasticsearc server. 
        /// This could be due to a malformed query, an issue with the Elasticsearch server, etc.</exception>
        /// <exception cref="SerializationException">Thrown for issues with serializing the request or deserializing the response.</exception>
        /// <exception cref="TimeoutException">This is thrown when the client-side request to Elasticsearch times out.</exception>
        /// <exception cref="OperationCanceledException">This is thrown when the operation is canceled, typically due to a timeout.</exception>
        /// <exception cref="AuthenticationException">This is thrown when there's an issue with authentication.</exception>
        Task<UpdateResponse<SearchTable>> UpdateSearchTable(string id, string propertyName, object newValue);
    }
}
