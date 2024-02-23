using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.DAL
{
    public interface IDocumentRepository
    {
        public void convertOCRToPDF(ImageAnalysisResult text);
    }
}
