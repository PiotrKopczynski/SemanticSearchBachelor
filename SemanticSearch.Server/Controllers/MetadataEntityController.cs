using Gremlin.Net.Driver.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Validation;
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
            MetadataEntityValidation.ValidateEntityLabel(label);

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
            MetadataEntityValidation.ValidateEntityLabel(metadataEntityDTO.EntityLabel);
            // Check that EntityEdges contain the necessary keys
            MetadataEntityValidation.ValidateVertexEdges(metadataEntityDTO.EntityEdges, ["fromVertexLabel", "fromVertexId", "toVertexLabel", "toVertexId"]);

            // Check for the required id property.
            // Note: The id corresponds to the name of an entity that is not a document.
            MetadataEntityValidation.ValidateEntityProperties(metadataEntityDTO.EntityProperties);

            string resultMessage = "Success!";

            await _metadataRepository.CreateVertex(metadataEntityDTO.EntityLabel, metadataEntityDTO.EntityProperties);

            // Check whether any edges need to be created
            if (metadataEntityDTO.EntityEdges != null && metadataEntityDTO.EntityEdges.Count != 0)
            {
                // Create the corresponding edges in the graph database
                foreach (var edge in metadataEntityDTO.EntityEdges)
                {
                    try
                    {
                        await _metadataRepository.CreateEdge(edge["fromVertexLabel"], edge["fromVertexId"],
                        edge["toVertexLabel"], edge["toVertexId"]);
                    }
                    catch (Exception)
                    {
                        // TODO: Delete the created vertex.
                        resultMessage = "Failed to create the entity";
                        throw;
                    }
                }
            }

            return Ok(resultMessage);
        }
    }

}
