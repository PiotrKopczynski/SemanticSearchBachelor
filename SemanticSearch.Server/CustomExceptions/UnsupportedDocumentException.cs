namespace SemanticSearch.Server.CustomExceptions
{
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
