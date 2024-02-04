using Azure.AI.Vision.ImageAnalysis;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class OCRRepository : IOCRRepository
    {
        private readonly IImageAnalysisService _imageAnalysisService;
        private readonly ILogger<OCRRepository> _logger;

        public OCRRepository(ILogger<OCRRepository> logger, IImageAnalysisService imageAnalysisService)
        {
            _logger = logger;
            _imageAnalysisService = imageAnalysisService;
        }
        public async Task<ImageAnalysisResult> ScanImage()
        {
            var result = await _imageAnalysisService.PerformOCR();
            return result;
        }
    }
}
