using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.Services
{
    public interface IImageAnalysisService
    {
        /// <summary>
        /// Function for performing OCR on a image file stream.
        /// </summary>
        /// <returns>
        /// A ImageAnalysisResult from Azure AI ImageAnalysis.
        /// </returns>
        /// <exception cref="AuthenticationFailedException"></exception>
        /// <exception cref="HttpRequestException"></exception>
        /// <exception cref="NotSupportedException"></exception>
        /// <exception cref="FileNotFoundException"></exception>
        /// <exception cref="IOException"></exception>
        Task<ImageAnalysisResult> PerformOCR(Stream imageStream);
    }
}
