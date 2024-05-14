namespace SemanticSearch.Server.CustomExceptions
{
    public class UserDatabaseException : Exception
    {
        public UserDatabaseException(string message) : base(message)
        {
        }

        public UserDatabaseException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
