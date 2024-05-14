using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Validation;
using Polly;
using SemanticSearch.Server.ExceptionHandling;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Gremlin.Net.Driver;
using SemanticSearch.Server.Services;
namespace SemanticSearch.Server.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MetadataEntityController : ControllerBase
    {
        private readonly IMetadataRepository _metadataRepository;
        private readonly ILogger<MetadataEntityController> _logger;
        private readonly IExceptionHandler _exceptionHandler;
        private readonly IUserPermissionsService _userPermissionsService;

        public MetadataEntityController(IMetadataRepository metadataRepository,
            ILogger<MetadataEntityController> logger,
            IExceptionHandler exceptionHandler,
            IUserPermissionsService userPermissionsService)
        {
            _metadataRepository = metadataRepository;
            _logger = logger;
            _exceptionHandler = exceptionHandler;
            _userPermissionsService = userPermissionsService;
        }

        /// <summary>
        /// Endpoint for searching through entities for a given label.
        /// </summary>
        /// <returns>
        /// An array containing the entity id's and names. Example: 
        /// [{"id": "exampleId","name": "exampleName"}]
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
        [Route("SearchMetadataEntityByName")]
        public async Task<IActionResult> SearchMetadataEntityByName(string label, string? searchString)
        { 
            // Validate the input
            var labelValidationResult = InputValidation.ValidateEntityLabel(label);

            // Check that no one tries to search for documents using this endpoint
            if (label == "document")
            {
                BadRequest("The entity label can not be document!");
            }

            if (!labelValidationResult.IsValid)
            {
                return BadRequest(labelValidationResult.ErrorMessage);
            }

            // Make the search case-insensitive
            if (!string.IsNullOrEmpty(searchString)) 
            {
                searchString = searchString.ToLowerInvariant();
            }

            string logMessage = "The MetadataEntityController:SearchMetadataEntityByName retrieval of user permissions failed for the user with claims: {claims}.";

            // Retrieve the permissions of the user
            var userPermittedBusinessResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var userGroupClaim = User.FindFirst("groups");
                if (userGroupClaim != null)
                {
                    string userGroup = userGroupClaim.Value;
                    var businessId = await _metadataRepository.GetUserGroupPermissions(userGroup);
                    if (businessId != null && businessId.Count > 0)
                    {
                        return Ok(businessId);
                    }
                }
                return BadRequest("Could not retrieve the permissions of the user. Contact an administrator for help.");
            }, logMessage, User.Claims);

            // If the result is not a OkObjectResult, something went wrong.
            if (userPermittedBusinessResult is not OkObjectResult userPermittedBusinessOkObjectResult)
            {
                return userPermittedBusinessResult;
            }
            // Retrieve the businessId from the okObjectResult
            ResultSet<dynamic>? businessIdResultSet = userPermittedBusinessOkObjectResult.Value as ResultSet<dynamic>;

            string? businessId = businessIdResultSet?.FirstOrDefault();

            if (businessId == null)
            {
                return new ObjectResult("Failed to retrieve user permissions.")
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }

            logMessage = "The MetadataEntityController:SearchMetadataEntityByName input given was label:{label}, searchString: {searchString}";

            if (businessId == "all" || (label != "location" && label != "business")) // All users have the permission to view all document-tags
            {
                return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                {
                    var result = await _metadataRepository.SearchEntityNames(label, searchString);
                    return Ok(result);
                }, logMessage, label, searchString);
            }
            else
            {
                if (label == "business")
                {
                    return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                    {
                        var result = await _metadataRepository.GetEntityNameAndId("business", businessId);
                        return Ok(result);
                    }, logMessage, label, searchString);
                }
                else // The label is "location"
                {
                    return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                    {
                        var result = await _metadataRepository.GetLocationsRelatedToBusinessIdsAndNames(businessId);
                        return Ok(result);
                    }, logMessage, label, searchString);
                }
            }
        }

        /// <summary>
        /// Endpoint for searching unique entity labels in the graph database.
        /// </summary>
        /// <returns>
        /// An array containing the resulting unique entity labels. Example: 
        /// searchString = "" -> ["business","location","project","documentTag"]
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

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var result = await _metadataRepository.SearchEntityLabels(searchString);
                return Ok(result);
            }, logMessage, searchString);
        }

        /// <summary>
        /// Endpoint for creating an entity in the graph database.
        /// The method takes in: 
        /// {"entityLabel": "string",
        /// "entityName": "string",
        /// "parentEdges": [{"parentLabel": "string","parentId": "string"}],
        /// "childEdges": [{"childLabel": "string","childId": "string"}]}
        /// Example 1: Create a documentTag without relations
        /// {"entityLabel": "documentTag",
        /// "entityName": "Ansattkontrakt",
        /// "parentEdges": null,
        /// "childEdges": null}
        /// Example 2: Create a documentTag related to a document:
        /// {"entityLabel": "documentTag",
        /// "entityName": "Ansattkontrakt",
        /// "parentEdges": [{"parentLabel": "document","parentId": "documentId"}],
        /// "childEdges": null}
        /// Example 3: Create a location related to a business, document and locationTag
        /// {"entityLabel": "location",
        /// "entityName": "Oslo",
        /// "parentEdges": [{"parentLabel": "business","parentId": "exampleId"}],
        /// "childEdges": [{"childLabel": "document","childId": "documentId"}, {"childLabel": "locationTag","childId": "exampleId"}]}
        /// </summary>
        /// <returns>
        /// The id of the created entity.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Success.
        /// - 400: The provided input is invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred. The entity was possibly created incorrectly.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPost]
        [Route("CreateMetadataEntity")] //Entity labels are for example document, business, location, etc.
        public async Task<IActionResult> CreateMetadataEntity([FromBody] CreateMetadataEntityDTO metadataEntityDTO)
        {
            // TODO: Do not let a user create a vertex with duplicate names.
            // Validate the input
            var validationResults = new[]
            {
                // Check that the provided label is valid
                InputValidation.ValidateEntityLabel(metadataEntityDTO.EntityLabel),
                // Validate the ParentEdges
                InputValidation.ValidateEdgeList(metadataEntityDTO.ParentEdges),
                // Validate the ChildEdges
                InputValidation.ValidateEdgeList(metadataEntityDTO.ChildEdges),
                // Validate that the name is valid
                InputValidation.ValidateEntityName(metadataEntityDTO.EntityName)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Check that no one tries to create a document using this endpoint
            if (metadataEntityDTO.EntityLabel == "document")
            {
                return BadRequest("The entity label can not be document!");
            }

            string? logMessage = "The MetadataEntityController:CreateMetadataEntity input given was metadataEntityDTO: {metadataEntityDTO}";

            string entityName = metadataEntityDTO.EntityName.ToLowerInvariant();
            string label = char.ToLowerInvariant(metadataEntityDTO.EntityLabel[0]) + metadataEntityDTO.EntityLabel[1..];
            // Check that a vertex with the same label and name property does not exist.
            var vertexCheckResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                bool exists = await _metadataRepository.VertexExistsByPropertyAndLabel("name", entityName, label);
                if (exists)
                {
                    return BadRequest($"A {metadataEntityDTO.EntityLabel} already exists with the name: {metadataEntityDTO.EntityName}");
                }
                return Ok(); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, metadataEntityDTO);

            // If the result is not a OkResult, something went wrong.
            if (vertexCheckResult is not OkResult)
            {
                return vertexCheckResult;
            }

            //Generate the document vertex id
            string VertexUuid = Guid.NewGuid().ToString();

            EntityProperties entityProperties = new()
            {
                Id = VertexUuid,
                Name = entityName,
                CreationDate = DateTime.UtcNow.ToString("MM-dd")
            };

            var vertexCreationResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await _metadataRepository.CreateVertex(metadataEntityDTO.EntityLabel, entityProperties);
                return Ok(); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, metadataEntityDTO);

            if (vertexCreationResult is not OkResult)
            {
                return vertexCreationResult;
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
                            metadataEntityDTO.EntityLabel, VertexUuid);
                    }
                }
                // Check whether any child edges need to be created
                if (metadataEntityDTO.ChildEdges?.Count > 0)
                {
                    foreach (var edge in metadataEntityDTO.ChildEdges)
                    {
                        // The keys of documentEdges have been checked previously in the method.
                        await _metadataRepository.CreateEdge(metadataEntityDTO.EntityLabel,
                            VertexUuid, edge.ChildLabel, edge.ChildId);
                    }
                }
            }
            catch (Exception e)
            {
                string? rollbackLogMessage = "The MetadataEntityController:CreateMetadataEntity rollback of vertex creation " +
                "has failed for the input: EntityName: {EntityName}, EntityLabel: {EntityLabel}";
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
                        await _metadataRepository.DeleteVertex(VertexUuid, metadataEntityDTO.EntityLabel);
                    });
                }
                catch (Exception rollbackException)
                {
                    // TODO: Escalate to manual deletion if an exception was thrown here
                    _logger.LogError(rollbackException, rollbackLogMessage, metadataEntityDTO);
                    return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured. The entity was created incorrectly.");
                }

                return BadRequest("The entity could not be created.");
            }

            return Ok(VertexUuid);
        }

        /// <summary>
        /// Endpoint for deleting a vertex in the graph database. The <paramref name="label"/> can
        /// not be equal to "document".
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Search succesful. Returns a "Success" message.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteMetadataEntity")]
        [Authorize(Policy = "Admin")] // Currently, only the admin can delete entities.
        public async Task<IActionResult> DeleteMetadataEntity(string id, string label)
        {
            // Validate the input
            var validationResults = new[]
            {
                InputValidation.ValidateId(id),
                InputValidation.ValidateEntityLabel(label),
            };

            // Check that no one tries to delete documents using this endpoint
            if (label == "document")
            {
                return BadRequest("The entity label can not be document!");
            }

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
            // the retry attempt number in seconds.
            string logMessage = "The MetadataEntityController:DeleteMetadataEntity input given was id: {id}, label: {label}.";
            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            var vertexDeletionResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await _metadataRepository.DeleteVertex(id, label);
                });
                return Ok(); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, id, label);

            if (vertexDeletionResult is not OkResult)
            {
                return vertexDeletionResult;
            }

            return Ok($"The entity with the label: {label} and id: {id} has been successfully deleted.");
        }

        /// <summary>
        /// Endpoint for updating the properties of a vertex in the graph database.
        /// An example of a use case of this endpoint is for example if you want to change
        /// the name of a documentTag. Then you set <paramref name="id"/> to the documentTag id,
        /// the <paramref name="label"/> to documentTag and properties to {"name" : "newName"}
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Creation. Returns a "Success" message.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPatch]
        [Route("UpdateMetadataEntityProperties")]
        public async Task<IActionResult> UpdateMetadataEntityProperties(string id, string label, [FromBody] Dictionary<string, object> properties, string? ownerId = null)
        {
            var validationResults = new[]
            {
                // Validate the label
                InputValidation.ValidateEntityLabel(label),
                // Validate the id
                InputValidation.ValidateId(id)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Check that there are properties to update
            if (properties.Count == 0) 
            {
                return BadRequest("No properties to update were provided.");
            }

            // Check user permissions
            var checkOwnershipResult = await _userPermissionsService.CheckOwnership(ownerId, "MetadataEntityController:UpdateMetadataEntityProperties", User, _metadataRepository);

            // If the result is not an OkResult, something went wrong.
            if (checkOwnershipResult is not OkResult)
            {
                return checkOwnershipResult;
            }

            string logMessage = "The MetadataEntityController:UpdateMetadataEntityProperties input given was label: {label}, id: {id}," +
                "properties: {properties}.";

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await _metadataRepository.SetEntityProperties(label, id, properties);
                return Ok("Success!"); // NOTE: In the future it will be probable that the is of the edge is returned to the frontend
            }, logMessage, label, id, properties);
        }

        /// <summary>
        /// Endpoint for creating an edge between two vertices the graph database.
        /// An example of a use case of this endpoint is for example if you want to add a 
        /// tag to an existing document or other entity.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Creation. Returns a "Success" message.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPatch]
        [Route("CreateRelationship")]
        public async Task<IActionResult> CreateRelationship(string fromLabel, string fromId, string toLabel, string toId, string? ownerId = null)
        {
            var validationResults = new[]
            {
                // Validate the labels
                InputValidation.ValidateEntityLabel(fromLabel),
                InputValidation.ValidateEntityLabel(toLabel),
                // Validate the ids
                InputValidation.ValidateId(fromId),
                InputValidation.ValidateId(toId)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Check user permissions
            var checkOwnershipResult = await _userPermissionsService.CheckOwnership(ownerId, "MetadataEntityController:CreateRelationship", User, _metadataRepository);

            // If the result is not an OkResult, something went wrong.
            if (checkOwnershipResult is not OkResult)
            {
                return checkOwnershipResult;
            }

            string? logMessage = "The MetadataEntityController:CreateRelationship input given was fromLabel: {fromLabel}, fromId: {fromId}," +
                "toLabel: {toLabel}, toId: {toId}.";
            // TODO: Include an update to the document lastUpdatedTimestamp property
            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await _metadataRepository.CreateEdge(fromLabel, fromId, toLabel, toId);
                return Ok("Success!"); // NOTE: In the future it will be probable that the id of the edge is returned to the frontend
            }, logMessage, fromLabel, fromId, toLabel, toId);
        }

        /// <summary>
        /// Endpoint for deleting an edge between two vertices the graph database.
        /// An example of a use case of this endpoint is for example if you want to remove a 
        /// tag from an existing document, business, location etc.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Creation. Returns a "Success" message.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPatch]
        [Route("DeleteRelationship")]
        public async Task<IActionResult> DeleteRelationship(string label1, string id1, string label2, string id2, string? ownerId = null)
        {
            var validationResults = new[]
            {
                // Validate the labels
                InputValidation.ValidateEntityLabel(label1),
                InputValidation.ValidateEntityLabel(label2),
                // Validate the ids
                InputValidation.ValidateId(id1),
                InputValidation.ValidateId(id2)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Check user permissions
            var checkOwnershipResult = await _userPermissionsService.CheckOwnership(ownerId, "MetadataEntityController:DeleteRelationship", User, _metadataRepository);

            // If the result is not an OkResult, something went wrong.
            if (checkOwnershipResult is not OkResult)
            {
                return checkOwnershipResult;
            }

            string? logMessage = "The MetadataEntityController:DeleteRelationship input given was label1: {label1}, id1: {id1}," +
                "label2: {label2}, id2: {id2}.";

            // TODO: Include an update to the document lastUpdatedTimestamp property
            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await _metadataRepository.DeleteEdges(label1, id1, label2, id2);
                return Ok("Success!");
            }, logMessage, label1, id1, label2, id2);
        }
      
        [HttpPost]
        [Route("AddUserGroup")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> AddUserGroup(AddUserGroupDTO addUserGroupDTO)
        {
            // Validate the input
            var idValidationResult = InputValidation.ValidateId(addUserGroupDTO.GroupId);
            var idListValidationResult = InputValidation.ValidateIdList(addUserGroupDTO.BusinessIds);

            if (!idValidationResult.IsValid && !idListValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }


            string logMessage = "The MetadataEntityController:AddUserGroup input given was addUserGroupDTO: {addUserGroupDTO}";

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await _metadataRepository.CreateUserGroup(addUserGroupDTO.GroupId, addUserGroupDTO.GroupName, addUserGroupDTO.BusinessIds);
                return Ok($"Succesfully added the {addUserGroupDTO.GroupName} user group.");
            }, logMessage, addUserGroupDTO);
        }
    }   
}
