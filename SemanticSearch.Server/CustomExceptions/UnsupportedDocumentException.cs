namespace SemanticSearch.Server.CustomExceptions
{
    /// <summary>
    /// Exception thrown when the document type provided for text extraction in <see cref="DocumentService"/> is not supported.
    /// </summary>
    public class UnsupportedDocumentException : Exception
    {
        public UnsupportedDocumentException(string message) : base(message)
        {
        }

        public UnsupportedDocumentException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
