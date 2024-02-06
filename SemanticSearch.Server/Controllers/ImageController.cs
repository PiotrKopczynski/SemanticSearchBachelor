using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using Azure.AI.Vision.ImageAnalysis;
using SemanticSearch.Server.Services;


namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController: ControllerBase
    {
        //private readonly ImageRepository _imageRepository;
        private readonly ILogger<ImageController> _logger;
        private readonly IOCRRepository _ocr;
        private readonly IAzureStorageService _azureStorageService;

        public ImageController(//IImageRepository imageRepository, 
            ILogger<ImageController> logger, IOCRRepository ocr,
            IAzureStorageService azureStorageService)
        {
            //_imageRepository = imageRepository;
            _logger = logger;
            _ocr = ocr;
            _azureStorageService = azureStorageService;
        }

        [HttpGet]
        [Route("GetImage")]
        public async Task<IActionResult> GetImage(string id)
        {
            try
            {
                var result = await _azureStorageService.GetBlob("sgsdgg", "BlobName", "images");
                // Create a FileStream to write the stream data to a file
                using (var fileStream = System.IO.File.Create("result.png"))
                {
                    await result.Item1.CopyToAsync(fileStream);
                }
                return Ok(result.Item2);
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image retrieval failed for the image. Error message: {Message}", e.Message);
                return BadRequest("Image retrieval failed");
            }
        }

        [HttpPost]
        [Route("AddImage")]
        public async Task<IActionResult> AddImage(string filename)
        {
            try
            {
                using FileStream stream = new FileStream("test.png", FileMode.Open);
                //var image = BinaryData.FromStream(stream);
                var result = await _azureStorageService.UploadBlob("sgsdgg", "test", "images", stream);
                if (result)
                {
                    return Ok(result);
                }
                else
                {
                    return BadRequest("Request Failed");
                }
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image addition failed for the image. Error message: {Message}", e.Message);
                return BadRequest("Image upload failed");
            }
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
