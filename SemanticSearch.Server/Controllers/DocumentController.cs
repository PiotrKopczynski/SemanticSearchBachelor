using iText.Kernel.Pdf;
using Microsoft.AspNetCore.Mvc;
using Nest;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentController : ControllerBase // The square brackets will be filled with the controller name.
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly ILogger<DocumentController> _logger;

        public DocumentController(IDocumentRepository documentRepository, ILogger<DocumentController> logger)
        {
            _documentRepository = documentRepository;
            _logger = logger;
        }



        [HttpGet]
        [Route("GetDocument")]
        public async Task<IActionResult> GetDocument(string id)
        {
            throw new NotImplementedException();
        }

        [HttpPost]
        [Route("UploadDocument")]
        public async Task<IActionResult> UploadDocument([FromBody] PdfDocument document)
        {
            throw new NotImplementedException();
        }

        [HttpPatch]
        [Route("UpdateDocument")]
        public async Task<IActionResult> UpdateDocument(string id)
        {
            throw new NotImplementedException();
        }

        [HttpDelete]
        [Route("DeleteDocument")]
        public async Task<IActionResult> DeleteDocument(string id)
        {
            throw new NotImplementedException();
        }
    }
}
