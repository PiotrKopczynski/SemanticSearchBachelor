using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using Azure.AI.Vision.ImageAnalysis;


namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController: ControllerBase
    {
        //private readonly ImageRepository _imageRepository;
        private readonly ILogger<ImageController> _logger;
        private readonly IOCRRepository _ocr;

        public ImageController(//IImageRepository imageRepository, 
            ILogger<ImageController> logger, IOCRRepository ocr)
        {
            //_imageRepository = imageRepository;
            _logger = logger;
            _ocr = ocr;
        }

        [HttpGet]
        [Route("GetImage")]
        public async Task<IActionResult> GetImage(string id)
        {
            throw new NotImplementedException();
        }

        [HttpPost]
        [Route("AddImage")]
        public async Task<IActionResult> AddImage([FromBody] Image image)
        {
            throw new NotImplementedException();
        }

        [HttpPatch]
        [Route("UpdateImage")]
        public async Task<IActionResult> UpdateImage(string id)
        {
            throw new NotImplementedException();
        }

        [HttpDelete]
        [Route("DeleteImage")]
        public async Task<IActionResult> DeleteImage(string id)
        {
            throw new NotImplementedException();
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
