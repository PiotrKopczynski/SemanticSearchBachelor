using Azure.AI.Vision.ImageAnalysis;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;


namespace SemanticSearch.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImageController: ControllerBase
    {
        private readonly IOCRRepository _ocr;
        private readonly ILogger<ImageController> _logger;


        public ImageController(IOCRRepository ocr, ILogger<ImageController> logger)
        {
            _ocr = ocr;
            _logger = logger;
        }

        [HttpGet]
        [Route("ScanImage")]
        public async Task<ImageAnalysisResult> ScanImage()
        {
            ImageAnalysisResult result = await _ocr.PerformOCR();
            return result;
        }
    }
}
