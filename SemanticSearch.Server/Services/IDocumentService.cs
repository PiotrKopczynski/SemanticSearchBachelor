namespace SemanticSearch.Server.Services
{
    public interface IDocumentService
    {
        /// <summary>
        /// Function for extracting raw text from a document.
        /// </summary>
        /// <returns>
        /// The raw text as a string and a boolean to indicate if the document is a text document.
        /// </returns>
        /// <exception cref="AuthenticationFailedException"></exception>
        /// <exception cref="HttpRequestException"></exception>
        /// <exception cref="NotSupportedException"></exception>
        /// <exception cref="FileNotFoundException"></exception>
        /// <exception cref="IOException"></exception>
        /// <exception cref="PdfException"></exception>
        Task<(string, bool)> TextFromDocument(IFormFile document);
        string FilterStopWords(string inputText);
        /// <summary>
        /// Function for generating a PDF file from an image file stream.
        /// </summary>
        /// <returns>
        /// A PDF file as a stream.
        /// </returns>
        /// <exception cref="AuthenticationFailedException"></exception>
        /// <exception cref="HttpRequestException"></exception>
        /// <exception cref="NotSupportedException"></exception>
        /// <exception cref="FileNotFoundException"></exception>
        /// <exception cref="IOException"></exception>
        Task<Stream> GeneratePDF(Stream documentStream, string contentType);
    }
}
