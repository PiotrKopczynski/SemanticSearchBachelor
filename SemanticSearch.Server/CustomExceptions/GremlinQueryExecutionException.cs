namespace SemanticSearch.Server.CustomExceptions
{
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
