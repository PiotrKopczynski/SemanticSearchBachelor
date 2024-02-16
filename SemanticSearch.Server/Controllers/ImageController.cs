using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using Azure.AI.Vision.ImageAnalysis;
using SemanticSearch.Server.Services;
using iText.Kernel.Pdf;


namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController: ControllerBase
    {
        private readonly IImageRepository _imageRepository;
        private readonly ILogger<ImageController> _logger;
        private readonly IAzureStorageService _azureStorageService;
        private readonly IImageAnalysisService _imageAnalysisService;

        public ImageController(ILogger<ImageController> logger, IAzureStorageService azureStorageService, IImageRepository imageRepository, IImageAnalysisService imageAnalysisService)
        {
            _imageRepository = imageRepository;
            _logger = logger;
            _azureStorageService = azureStorageService;
            _imageAnalysisService = imageAnalysisService;
        }

        [HttpGet]
        [Route("GetImage")]
        public async Task<IActionResult> GetImage(string id)
        {
            try
            {
                var result = await _azureStorageService.GetBlob(id, "images");
                if (result == null)
                {
                    return BadRequest("Image retrieval failed");
                }
                // Create a FileStream to write the stream data to a file
                using (var fileStream = System.IO.File.Create("result.png"))
                {
                    await result.CopyToAsync(fileStream);
                }
                return Ok("Upload successful");
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image retrieval failed for the image. Error message: {Message}", e.Message);
                return BadRequest("Image retrieval failed with an exception");
            }
        }

        [HttpPost]
        [Route("UploadImage")]
        public async Task<IActionResult> UploadImage(IFormFile image, string title)
        {
            // This method will overwrite an existing blob if the ID matches an existing blob.
            try
            {
                // TODO: Add code to the ImageRepository for performing OCR on the image.
                // TODO: Add code to the ImageRepository for generating the metadata for the image and then storing the metadata and the image.
                // TODO: Add code to the ImageRepository for converting the image text to a searchtable object and store it in the elasticsearch index.

                //using FileStream stream = new FileStream("test.png", FileMode.Open); This opens a local file.

                // Check the image file.
                if (image == null || image.Length == 0) 
                {
                    return BadRequest("No image was provided.");
                }
                if (string.IsNullOrEmpty(title))
                {
                    return BadRequest("Invalid title.");
                }
                // Using defines a scope for disposable objects.
                using (var stream = new MemoryStream())
                {
                    await image.CopyToAsync(stream);
                    // Resetting the memory stream position to the beginning to ensure that the entire content of the stream is sent to the storage.
                    stream.Position = 0;
                    //In the future the id will be obtained from indexing the searchtable
                    var result = await _azureStorageService.UploadBlob("sgsdgg", "images", stream);
                    if (result)
                    {
                        return Ok(result);
                    }
                    else
                    {
                        return BadRequest("Image upload failed");
                    }
                }
                
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image addition failed for the image. Error message: {Message}", e.Message);
                return BadRequest("Image upload resultet in an exception.");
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
            // TODO: Add code for deleting the corresponding pdf and searchtable.
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("Invalid id");
                }
                var result = await _azureStorageService.DeleteBlob(id, "images");
                if (result)
                {
                    return Ok(result);
                }
                else
                {
                    return BadRequest("Image deletion failed");
                }

            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image deletion failed for the id: {id}. Error message: {Message}", id, e.Message);
                return BadRequest("Image deletion failed");
            }
        }

        [HttpGet]
        [Route("GeneratePdf")]
        public async Task<PdfDocument>GeneratePdf(string id)
        {
            throw new NotImplementedException();
        }


        [HttpGet]
        [Route("ScanImage")]
        public async Task<ImageAnalysisResult> ScanImage()
        {
            var result = await _imageAnalysisService.PerformOCR();
            _imageRepository.convertOCRToPDF(result);
            return result;
        }
    }
}
