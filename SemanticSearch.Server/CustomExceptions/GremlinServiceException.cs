namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// An exception that is thrown when the <see cref="Services.GremlinService"/> initialization throws an error.
    /// </summary>
    public class GremlinServiceException : Exception
    {
        public GremlinServiceException(string message) : base(message)
        {
        }

        public GremlinServiceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
