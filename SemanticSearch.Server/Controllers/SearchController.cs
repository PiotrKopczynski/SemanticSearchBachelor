using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Helpers;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SearchController : ControllerBase
    {
        private readonly ISearchTableRepository _searchTableRepository;
        private readonly IStopWordFilter _stopWordFilter;
        private readonly IMetadataRepository _metadataRepository;
        private readonly ILogger<SearchController> _logger;

        public SearchController(ISearchTableRepository searchTableRepository, 
            IStopWordFilter stopWordFilter,
            IMetadataRepository metadataRepository,
            ILogger<SearchController> logger)
        {
            _searchTableRepository = searchTableRepository;
            _stopWordFilter = stopWordFilter;
            _metadataRepository = metadataRepository;
            _logger = logger;
        }

        [HttpGet]
        [Route("SearchDocuments")]
        public async Task<IActionResult> SearchDocuments(string? searchString)
        {
            // TODO: Add pagination of the results.

            // Check if searchString is null or empty
            if (string.IsNullOrEmpty(searchString))
            {
                _logger.LogError("[SearchController] Search string is null or empty.");
                return BadRequest(); // Return BadRequest without message
            }

            // Perform the search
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

        [HttpPost]
        [Route("TestWordFiltering")]
        // This endpoint is only used for testing of the stop word filtering methods.
        public IActionResult FilterStopWords(string text)
        {
            var result = _stopWordFilter.FilterStopWords(text);
            if (result == null)
            {
                return BadRequest("Word filtering failed.");
            }
            return Ok(result);
        }

        [HttpGet]
        [Route("TestEntitySearch")]
        // This endpoint is only used for testing of the stop word filtering methods.
        public IActionResult TestEntitySearch(string label,string? searchString)
        {
            var result = _metadataRepository.SearchEntitiesById(label, searchString);
            if (result == null)
            {
                return BadRequest("Epic fail.");
            }
            return Ok(result.Result);
        }
    }
}
