using Azure.AI.Vision.ImageAnalysis;
using System.Reflection.Metadata;

namespace SemanticSearch.Server.DAL
{
    public interface IOCRRepository
    {
        Task<ImageAnalysisResult> PerformOCR();

    }
}
