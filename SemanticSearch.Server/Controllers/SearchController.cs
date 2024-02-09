using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SearchController : ControllerBase
    {
        private readonly ISearchTableRepository _searchTableRepository;
        private readonly ILogger<SearchController> _logger;

        public SearchController(ISearchTableRepository searchTableRepository, 
            ILogger<SearchController> logger)
        {
            _searchTableRepository = searchTableRepository;
            _logger = logger;
        }

        [HttpGet]
        [Route("SearchDocuments")]
        public async Task<IActionResult> SearchDocuments(string? searchString)
        {
            // TODO: Add pagination of the results.
            searchString = searchString ?? "";
            var result = await _searchTableRepository.Search(searchString);
            if (result == null)
            {
                _logger.LogError("[SearchController] Documents not found while executing _documentRepository.Search()");
                return NotFound("Document search returned empty or null.");
            }
            else
            {
                //var id = result.Hits.Select(h => h.Id).ToList(); // Id's of the documents for future use in the frontend
                return Ok(result.Documents.ToList());
            }
        }

        [HttpPost]
        [Route("AddSearchTable")]
        // This endpoint is only used for testing of the elasticsearch resource. There will not be
        // an endpoint for adding just the searchtable.
        public async Task<IActionResult> AddDocument([FromBody] SearchTable searchTable)
        {
            if (ModelState.IsValid)
            {
                var result = await _searchTableRepository.AddSearchTable(searchTable);
                return Ok(result.IsValid);
            }
            _logger.LogWarning("[SearchController] SearchTable addition failed for the searchtable: {searchTable}", searchTable);
            return BadRequest("SearchTable creation failed");
        }
    }
}
