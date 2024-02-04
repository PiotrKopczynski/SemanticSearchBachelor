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

        public ImageController(ILogger<ImageController> logger, IOCRRepository ocr)
        {
            _logger = logger;
            _ocr = ocr;
        }

        [HttpGet]
        [Route("ScanImage")]
        public async Task<ImageAnalysisResult> ScanImage()
        {
            _logger.LogInformation("Starting the process of scanning an image for text");
            ImageAnalysisResult result = await _ocr.ScanImage();
            _logger.LogInformation("Scanning of image completed succesfully");
            return result;
        }
    }
}
