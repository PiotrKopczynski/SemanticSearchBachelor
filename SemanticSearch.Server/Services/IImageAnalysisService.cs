using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.Services
{
    public interface IImageAnalysisService
    {
        Task InitImageAnalysisService();
        Task<ImageAnalysisResult> PerformOCR();
    }
}
