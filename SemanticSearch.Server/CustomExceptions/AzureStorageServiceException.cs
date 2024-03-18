namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// An exception that is thrown when the <see cref="Services.AzureStorageService"/> initialization throws an error.
    /// </summary>
    public class AzureStorageServiceException : Exception
    {
        public AzureStorageServiceException(string message) : base(message)
        {
        }

        public AzureStorageServiceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
