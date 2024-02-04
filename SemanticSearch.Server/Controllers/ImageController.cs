using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;


namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImageController : ControllerBase
    {
        //private readonly ImageRepository _imageRepository;
        private readonly ILogger<ImageController> _logger;

        public ImageController(//IImageRepository imageRepository, 
            ILogger<ImageController> logger)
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
    }
}
