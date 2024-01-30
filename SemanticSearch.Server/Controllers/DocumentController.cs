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
        [Route("SearchDocuments")]
        public async Task<IActionResult> SearchDocuments(string? searchString)
        {
            var result = await _documentRepository.Search(searchString);
            if (result == null)
            {
                _logger.LogError("[DocumentController] Documents not found while executing _documentRepository.Search()");
                return NotFound("Document search returned empty or null.");
            }
            else
            {
                var id = result.HitsMetadata.Hits.ElementAt(0).Id; // Id of the document for future use
                return Ok(result.Documents.ToList());
            }
        }

        [HttpPost]
        [Route("AddDocument")]
        public async Task<IActionResult> AddDocument([FromBody] Document document)
        {
            if (ModelState.IsValid)
            {
                var result = await _documentRepository.Add(document);
                return Ok(result);
            }
            _logger.LogWarning("[DocumentController] Document addition failed for the flashcardDTO: {flashcardDTO}", document);
            return BadRequest("Flashcard creation failed");
        }
    }
}
