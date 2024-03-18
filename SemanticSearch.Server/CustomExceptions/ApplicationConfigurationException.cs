namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// Exception thrown when application configuration is missing.
    /// </summary>
    public class ApplicationConfigurationException : Exception
    {
        public ApplicationConfigurationException(string message) : base(message)
        {
        }

        public ApplicationConfigurationException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
