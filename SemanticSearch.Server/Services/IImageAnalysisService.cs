using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.Services
{
    public interface IImageAnalysisService
    {
        Task<ImageAnalysisResult> PerformOCR(IFormFile image);
    }
}
