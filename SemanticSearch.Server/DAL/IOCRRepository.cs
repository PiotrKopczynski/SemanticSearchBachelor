using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.DAL
{
    public interface IOCRRepository
    {
        Task<ImageAnalysisResult> PerformOCR();

    }
}
