namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// An exception that is thrown when the <see cref="Services.ElasticsearchService"/> initialization throws an error.
    /// </summary>
    public class ElasticSearchServiceException : Exception
    {
        public ElasticSearchServiceException(string message) : base(message)
        {
        }

        public ElasticSearchServiceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
