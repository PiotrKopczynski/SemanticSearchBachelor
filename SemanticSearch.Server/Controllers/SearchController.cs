using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;

namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SearchController : ControllerBase
    {
        //private readonly ISearchTableRepository _searchTableRepository;
        private readonly ILogger<SearchController> _logger;
        private readonly IDocumentRepository _documentRepository;

        public SearchController(//ISearchTableRepository searchTableRepository, 
            IDocumentRepository documentRepository,
            ILogger<SearchController> logger)
        {
            //_searchTableRepository = imageRepository;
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
                _logger.LogError("[SearchController] Documents not found while executing _documentRepository.Search()");
                return NotFound("Document search returned empty or null.");
            }
            else
            {
                var id = result.Hits.Select(h => h.Id).ToList(); // Id's of the documents for future use in the frontend
                return Ok(result.Documents.ToList());
            }
        }
    }
}
