using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SearchController : ControllerBase
    {
        private readonly ISearchTableRepository _searchTableRepository;
        private readonly IMetadataRepository _metadataRepository;
        private readonly ILogger<SearchController> _logger;

        public SearchController(ISearchTableRepository searchTableRepository, 
            IMetadataRepository metadataRepository,
            ILogger<SearchController> logger)
        {
            _searchTableRepository = searchTableRepository;
            _metadataRepository = metadataRepository;
            _logger = logger;
        }

        //Change method to Post when we add filters to the search
        [HttpGet]
        [Route("SearchDocuments")]
        public async Task<IActionResult> SearchDocuments(string? searchString)
        {
            // TODO: Inform the user if there are no results to show.

            // Check if searchString is null or empty
            if (string.IsNullOrEmpty(searchString))
            {
                _logger.LogError("[SearchController] Search string is null or empty.");
                return BadRequest(); // Return BadRequest without message
            }
            // Temporary variables to avoid errors.
            List<string> idList = [];
            int pageNumber = 1;
            int pageSize = 10;
            // Perform the search
            var result = await _searchTableRepository.Search(searchString, idList, pageNumber, pageSize);
            if (result == null)
            {
                _logger.LogError("[SearchController] Documents not found while executing _documentRepository.Search()");
                return NotFound("Document search returned empty or null.");
            }
            if (!result.IsValid || result.ServerError != null)
            {
                // TODO: Change to server error.
                return NotFound("Document search returned empty or null.");
            }
            if (result.TimedOut)
            {
                // TODO: Change to server error.
                return NotFound("Request timed out.");
            }
            else
            {
                //var id = result.Hits.Select(h => h.Id).ToList(); // Id's of the documents for future use in the frontend
                return Ok( result.Documents.ToList());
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
                var indexResponse = await _searchTableRepository.AddSearchTable(searchTable);
                // Check that the response if valid
                if (!indexResponse.IsValid || indexResponse.ServerError != null)
                {
                    _logger.LogError("[DocumentController] The returned value of the AddSearchTable method is not valid. The resulting elasticsearch server error: {ServerError}" +
                        ", the provided SearchTable: {SearchTable}", indexResponse.ServerError, searchTable);
                    return StatusCode(StatusCodes.Status500InternalServerError, "One of the services failed to process the request.");
                }
                return Ok("Success!");
            }
            _logger.LogWarning("[SearchController] SearchTable addition failed for the searchtable: {searchTable}", searchTable);
            return BadRequest("SearchTable creation failed");
        }
    }
}
