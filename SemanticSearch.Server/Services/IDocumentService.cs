using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.Services
{
    public interface IDocumentService
    {
        Task<(string, bool)> textFromDocument(IFormFile document);
        string FilterStopWords(string inputText);
        void convertOCRToPDF(ImageAnalysisResult ocrResult);
    }
}
