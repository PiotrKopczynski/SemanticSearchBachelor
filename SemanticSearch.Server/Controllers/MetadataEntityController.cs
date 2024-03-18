using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Validation;
using Polly;
using System.ComponentModel.DataAnnotations;
using System.Security.Authentication;
using System.Reflection.Emit;
using Gremlin.Net.Driver.Exceptions;
using iText.Kernel.Pdf;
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

        /// <summary>
        /// Endpoint for searching through entities for a given label.
        /// </summary>
        /// <returns>
        /// An array containing the entity id's. Example: 
        /// searchString = "" -> ["Kristiansand","Oslo"]
        /// The array can be empty.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Search succesful with the results in the body.
        /// - 400: The provided <paramref name="label"/> is invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpGet]
        [Route("SearchMetadataEntitiesById")]
        public async Task<IActionResult> SearchMetadataEntitiesById(string label, string? searchString, string loggingMessage)
        {
            // Validate the input
            var labelValidationResult = UserInputValidation.ValidateEntityLabel(label); // label == document is invalid

            if (!labelValidationResult.IsValid)
            {
                return BadRequest(labelValidationResult.ErrorMessage);
            }

            // Make the search case-insensitive
            if (!string.IsNullOrEmpty(searchString)) 
            {
                searchString = searchString.ToLowerInvariant();
            }

            string logMessage = "The MetadataEntityController:SearchMetadataEntitiesById input given was label:{label}, searchString: {searchString}";

            try
            {
                var result = await _metadataRepository.SearchEntityIds(label, searchString);
                return Ok(result);
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, label, searchString);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, label, searchString);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, label, searchString);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }
        }

        /// <summary>
        /// Endpoint for searching unique entity labels in the graph database.
        /// </summary>
        /// <returns>
        /// An array containing the resulting unique entity labels. Example: 
        /// searchString = "" -> ["business","location","document","project","documentTag"]
        /// The array can be empty.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Search succesful with the results in the body.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpGet]
        [Route("SearchEntityLabels")] //Entity labels are for example document, business, location, etc.
        public async Task<IActionResult> SearchEntityLabels(string? searchString)
        {
            // TODO: This method unfortunately involves scanning all nodes in the database, future approach
            // would be to keep track of the existing labels in a separate storage.

            // Make the search case-insensitive
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.ToLowerInvariant();
            }

            string logMessage = "The MetadataEntityController:SearchEntityLabels input given was searchString: {searchString}";

            try
            {
                var result = await _metadataRepository.SearchEntityLabels(searchString);
                return Ok(result);
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, searchString);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage,searchString);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, searchString);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }
        }

        /// <summary>
        /// Endpoint for creating an entity in the graph database.
        /// The method takes in: 
        /// {"entityLabel": "string",
        /// "entityId": "string",
        /// "parentEdges": [{"parentLabel": "string","parentId": "string"}],
        /// "childEdges": [{"childLabel": "string","childId": "string"}]}
        /// Example 1: Create a documentTag without relations
        /// {"entityLabel": "documentTag",
        /// "entityId": "Ansattkontrakt",
        /// "parentEdges": null,
        /// "childEdges": null}
        /// Example 2: Create a documentTag related to a document:
        /// {"entityLabel": "documentTag",
        /// "entityId": "Ansattkontrakt",
        /// "parentEdges": [{"parentLabel": "document","parentId": "documentId"}],
        /// "childEdges": null}
        /// Example 3: Create a location related to a business, document and locationTag
        /// {"entityLabel": "location",
        /// "entityId": "Oslo",
        /// "parentEdges": [{"parentLabel": "business","parentId": "Evidi"}],
        /// "childEdges": [{"childLabel": "document","childId": "documentId"}, {"childLabel": "locationTag","childId": "Hovedkontor"}]}
        /// </summary>
        /// <returns>
        /// The id of the created entity.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Success.
        /// - 400: The provided input is invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPost]
        [Route("CreateMetadataEntity")] //Entity labels are for example document, business, location, etc.
        public async Task<IActionResult> CreateMetadataEntity([FromBody] MetadataEntityDTO metadataEntityDTO)
        {
            // Validate the input
            var validationResults = new[]
            {
                // Check that the provided label is valid
                UserInputValidation.ValidateEntityLabel(metadataEntityDTO.EntityLabel),
                // Validate the ParentEdges
                UserInputValidation.ValidateEdgeInformation(metadataEntityDTO.ParentEdges),
                // Validate the ChildEdges
                UserInputValidation.ValidateEdgeInformation(metadataEntityDTO.ChildEdges),
                // Validate that the id is valid
                UserInputValidation.ValidateId(metadataEntityDTO.EntityId)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            EntityProperties entityProperties = new()
            {
                Id = metadataEntityDTO.EntityId.ToLowerInvariant(),
                CreationDate = DateTime.UtcNow.ToString("MM-dd")
            };

            string? logMessage = "The MetadataEntityController:CreateMetadataEntity input given was metadataEntityDTO: {metadataEntityDTO}";
            string? rollbackLogMessage = "The MetadataEntityController:CreateMetadataEntity rollback of vertex creation " +
                "has failed for the input: EntityId: {EntityId}, EntityLabel: {EntityLabel}";

            try
            {
                await _metadataRepository.CreateVertex(metadataEntityDTO.EntityLabel, entityProperties);
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, metadataEntityDTO);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, metadataEntityDTO);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, metadataEntityDTO);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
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
            catch (Exception e)
            {
                _logger.LogWarning(e, "There has been an error creating metadata-entity vertex edges for the input metadataEntityDTO: {metadataEntityDTO}" +
                    ", There will be an attempt at deleting the created metadata-entity vertex.", metadataEntityDTO);
                // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
                // the retry attempt number in seconds.
                var retryPolicy = Policy
                    .Handle<Exception>()
                    .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
                // If the action below throws an exception, the policy will catch it and retry the action.
                // If the action still fails after all the retries, the policy will rethrow the exception.
                try
                {
                    await retryPolicy.ExecuteAsync(async () =>
                    {
                        _logger.LogWarning("Attempting to rollback the metadata-entity creation...");
                        await _metadataRepository.DeleteVertex(metadataEntityDTO.EntityId, metadataEntityDTO.EntityLabel);
                    });
                }
                catch (AuthenticationException rollbackException)
                {
                    // TODO: Escalate to manual deletion if an exception was thrown here
                    _logger.LogError(rollbackException, rollbackLogMessage, metadataEntityDTO);
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
                }
                catch (TimeoutException rollbackException)
                {
                    // TODO: Escalate to manual deletion if an exception was thrown here
                    _logger.LogError(rollbackException, rollbackLogMessage, metadataEntityDTO);
                    return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
                }
                catch (Exception rollbackException)
                {
                    // TODO: Escalate to manual deletion if an exception was thrown here
                    _logger.LogError(rollbackException, rollbackLogMessage, metadataEntityDTO);
                    return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
                }
                return BadRequest("The entity could not be created.");
            }

            return Ok(metadataEntityDTO.EntityId);
        }
    }

}
