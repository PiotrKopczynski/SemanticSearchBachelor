namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// Exception thrown when there has been an error executing a query in the <see cref="Services.GremlinService"/>.
    /// </summary>
    public class GremlinQueryExecutionException : Exception
    {
        public GremlinQueryExecutionException(string message) : base(message)
        {
        }

        public GremlinQueryExecutionException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
