using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Validation;
using Polly;
namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MetadataEntityController : ControllerBase
    {
        private readonly IMetadataRepository _metadataRepository;
        private readonly ILogger<MetadataEntityController> _logger;

        public MetadataEntityController(IMetadataRepository metadataRepository,
            ILogger<MetadataEntityController> logger)
        {
            _metadataRepository = metadataRepository;
            _logger = logger;
        }

        [HttpGet]
        [Route("SearchMetadataEntitiesById")]
        // Returns an array of strings
        public async Task<IActionResult> SearchMetadataEntitiesById(string label, string? searchString)
        {
            // Check that the provided label is valid
            UserInputValidation.ValidateEntityLabel(label);

            var result = await _metadataRepository.SearchEntityLabels(label, searchString);

            return Ok(result);
        }

        [HttpGet]
        [Route("GetAllEntityLabels")] //Entity labels are for example document, business, location, etc.
        public async Task<IActionResult> SearchEntityLabels(string? searchString)
        {
            // TODO: This method unfortunately involves scanning all nodes in the database, future approach
            // would be to keep track of the existing labels in a separate storage.

            var result = await _metadataRepository.SearchEntityLabels(searchString);

            return Ok(result);
        }

        [HttpPost]
        [Route("CreateMetadataEntity")] //Entity labels are for example document, business, location, etc.
        public async Task<IActionResult> CreateMetadataEntity([FromBody] MetadataEntityDTO metadataEntityDTO)
        {
            // TODO: implement rollback that will just be the deletion of the created vertex if the edge creation fails since
            // deleting the vertex automatically deletes any related edges.

            // Check that the provided label is valid
            UserInputValidation.ValidateEntityLabel(metadataEntityDTO.EntityLabel);
            // Validate the ParentEdges
            UserInputValidation.ValidateEdgeInformation(metadataEntityDTO.ParentEdges);
            // Validate the ChildEdges
            UserInputValidation.ValidateEdgeInformation(metadataEntityDTO.ChildEdges);
            // Validate that the id is valid
            UserInputValidation.ValidateId(metadataEntityDTO.EntityId);

            EntityProperties entityProperties = new()
            {
                Id = metadataEntityDTO.EntityId,
                CreationDate = DateTime.UtcNow.ToString("MM-dd")
            };

            try
            {
                await _metadataRepository.CreateVertex(metadataEntityDTO.EntityLabel, entityProperties);
            }
            catch (Exception)
            {
                // TODO: Decide error handling.
                return BadRequest("Entity creation failed");
            }

            try
            {
                // Check whether any parent edges need to be created
                if (metadataEntityDTO.ParentEdges?.Count > 0)
                {
                    foreach (var edge in metadataEntityDTO.ParentEdges)
                    {
                        // The keys of documentEdges have been checked previously in the method.
                        await _metadataRepository.CreateEdge(edge.ParentLabel, edge.ParentId,
                            metadataEntityDTO.EntityLabel, metadataEntityDTO.EntityId);
                    }
                }
                // Check whether any child edges need to be created
                if (metadataEntityDTO.ChildEdges?.Count > 0)
                {
                    foreach (var edge in metadataEntityDTO.ChildEdges)
                    {
                        // The keys of documentEdges have been checked previously in the method.
                        await _metadataRepository.CreateEdge(metadataEntityDTO.EntityLabel, 
                            metadataEntityDTO.EntityId, edge.ChildLabel, edge.ChildId);
                    }
                }
            }
            catch (Exception)
            {
                // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
                // the retry attempt number in seconds.
                var retryPolicy = Policy
                    .Handle<Exception>()
                    .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
                // If the action below throws an exception, the policy will catch it and retry the action.
                // If the action still fails after all the retries, the policy will rethrow the exception.
                await retryPolicy.ExecuteAsync(async () =>
                {
                    // TODO: Maybe log a warning here.
                    await _metadataRepository.DeleteVertex(metadataEntityDTO.EntityId, metadataEntityDTO.EntityLabel);
                });
                return BadRequest("Entity creation failed");
            }

            return Ok(metadataEntityDTO.EntityId);
        }
    }

}
