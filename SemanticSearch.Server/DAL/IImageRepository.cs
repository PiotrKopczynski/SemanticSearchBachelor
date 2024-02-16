using Azure.AI.Vision.ImageAnalysis;

namespace SemanticSearch.Server.DAL
{
    public interface IImageRepository
    {
        public void convertOCRToPDF(ImageAnalysisResult text);
    }
}
