using Aspose.Words.Themes;
using Gremlin.Net.Driver;
using Gremlin.Net.Process.Traversal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Polly;
using Polly.Retry;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using SemanticSearch.Server.Validation;
using System;
using System.Reflection.Emit;
using System.Security.Authentication;

namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DeleteController : ControllerBase
    {
        private readonly ILogger<DocumentController> _logger;
        private readonly IAzureStorageService _azureStorageService;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IDocumentService _documentService;
        private readonly ISearchTableRepository _searchTableRepository;

        public DeleteController(ILogger<DocumentController> logger,
            IAzureStorageService azureStorageService,
            IMetadataRepository metadataRepository,
            IDocumentService documentService,
            ISearchTableRepository searchTableRepository)
        {
            _logger = logger;
            _azureStorageService = azureStorageService;
            _metadataRepository = metadataRepository;
            _documentService = documentService;
            _searchTableRepository = searchTableRepository;
        }

        /// <summary>
        /// Endpoint for deleting all versions of a document from each database.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: All documents were successfully deleted.
        /// - 207: Some documents were only partially deleted..
        /// - 400: The provided <paramref name="versionId"/> is invalid.
        /// - 404: No documents were found for the provided <paramref name="versionId"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteAllDocumentVersions")]
        public async Task<IActionResult> DeleteAllDocumentVersions(string versionId)
        {
            // Validate the input
            var idValidationResult = UserInputValidation.ValidateId(versionId);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DeleteController:DeleteAllDocumentVersions input given was id: {id}.";
            ResultSet<dynamic>? documentIds;
            // Get the id's of documents that share the versionId
            try
            {
                documentIds = await _metadataRepository.GetIdByLabelAndProperty("document", "versionId", versionId);
                if (documentIds?.Count == 0)
                {
                    return NotFound("No documents found for the given version.");
                }
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, versionId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, versionId);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, versionId);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }

            List<Task<bool>> versionDeletions = new List<Task<bool>>();

            // Start the version deletions
            foreach (var id in documentIds)
            {
                versionDeletions.Add(DeleteDocument(id));
            }

            // Wait for all deletions to complete
            var results = await Task.WhenAll(versionDeletions);

            if (results.Any(result => !result))
            {
                //var failedIds = documentIds.Where((id, index) => !results[index]).Select(id => id.ToString());
                // Maybe consider returning the id's of failed deletions to the frontend.
                return StatusCode(StatusCodes.Status207MultiStatus, "Some documents were only partially deleted.");
            }

            return Ok("All documents were successfully deleted.");
        }

        /// <summary>
        /// Endpoint for deleting a single version of a document from each database.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: The document was successfully deleted.
        /// - 207: The document only partially deleted and or the update of the next version failed while the
        /// update of the previous version succeded.
        /// - 400: One of the provided ids is invalid.
        /// - 404: No document was found for the provided <paramref name="documentId"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred, or a version control update failed.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteDocumentVersion")]
        public async Task<IActionResult> DeleteDocumentVersion(string documentId, string? previousVersionId, string? nextVersionId)
        {
            // Validate the input
            var validationResults = new[]
            {
                UserInputValidation.ValidateId(documentId),
                //UserInputValidation.ValidateId(previousVersionId),
                //UserInputValidation.ValidateId(nextVersionId)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            string logMessage = "The DeleteController:DeleteDocumentVersion input given was documentId: {documentId}, " +
                "previousVersionId: {previousVersionId}, nextVersionId: {nextVersionId}.";

            // Check that the document exists to ensure that the provided version ids are correct since there is no way
            // of knowing from the update function whether the document that you tried to update existed.
            try
            {
                bool exists = await _metadataRepository.VertexExistsByIdAndLabel(documentId, "document");
                if (!exists)
                {
                    return NotFound("No document was found for the provided id");
                }
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, documentId, previousVersionId, nextVersionId);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the deletion request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, documentId, previousVersionId, nextVersionId);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, documentId, previousVersionId, nextVersionId);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }

            Dictionary<string, object> properties = [];
            bool bothDocumentVersionsUpdated = true;

            // Update the version control information of the next and previous versions of the documents
            if (!string.IsNullOrEmpty(previousVersionId) && !string.IsNullOrEmpty(nextVersionId))// The document has a next and previour version
            {
                // Start the update of the previous version
                properties["nextVersionId"] = nextVersionId;
                var previousDocumentUpdated = await SafeUpdateDocumentVersion(_metadataRepository.SetEntityProperty("document", previousVersionId, properties),
                    documentId, previousVersionId, nextVersionId, logMessage);
                if (!previousDocumentUpdated)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "The version control update failed. The document was not deleted.");
                }
                // Start the update of the next version
                // We assume that the retry policy will complete the update most of the time. If not, we decide that a rollback
                // of the first update is not necessary, and that we will escalate to a manual update instead.
                properties = new Dictionary<string, object>
                {
                    { "previousVersionId", previousVersionId },
                };
                bothDocumentVersionsUpdated = await SafeUpdateDocumentVersion(_metadataRepository.SetEntityProperty("document", nextVersionId, properties),
                    documentId, previousVersionId, nextVersionId, logMessage);

            }
            else if (!string.IsNullOrEmpty(previousVersionId)) // The document is the newest and has an old version
            {
                properties["nextVersionId"] = "";
                properties["isDepreciated"] = false;
                properties["DepreciationDate"] = "";
                bool updated = await SafeUpdateDocumentVersion(_metadataRepository.SetEntityProperty("document", previousVersionId, properties),
                    documentId, previousVersionId, nextVersionId, logMessage);
                if (!updated)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "The version control update failed. The document was not deleted.");
                }
            }
            else if (!string.IsNullOrEmpty(nextVersionId))// The document is the oldest version
            {
                properties["previousVersionId"] = "";
                bool updated = await SafeUpdateDocumentVersion(_metadataRepository.SetEntityProperty("document", nextVersionId, properties),
                    documentId, previousVersionId, nextVersionId, logMessage);
                if (!updated)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "The version control update failed. The document was not deleted.");
                }
            }

            var result = await DeleteDocument(documentId);

            if (result == false && !bothDocumentVersionsUpdated)
            {
                return StatusCode(StatusCodes.Status207MultiStatus, "The document was only partially deleted. " +
                    "And the previous version of the document was not updated properly.");
            }
            if (result == false)
            {
                return StatusCode(StatusCodes.Status207MultiStatus, "The document was only partially deleted.");
            }
            if (!bothDocumentVersionsUpdated)
            {
                return StatusCode(StatusCodes.Status207MultiStatus, "The previous version of the document was not updated properly.");
            }

            return Ok("Success!");
        }

        /// <summary>
        /// Function for deleting a document from the databases. The deletion tasks will be done in parallel.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the whole document deletion was successful, and false otherwise.
        /// </returns>
        private async Task<bool> DeleteDocument(string id)
        {
            string logMessage = "One of the deletion tasks in DeleteController:DeleteDocument has failed." +
                " Escalation needed. The input given was id: {id}.";

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
            // the retry attempt number in seconds.
            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            // Start the deletion tasks
            var blobDeletion = SafeDelete(_azureStorageService.DeleteBlob(id), logMessage, id, retryPolicy);
            var metadataDeletion = SafeDelete(_metadataRepository.DeleteVertex(id, "document"), logMessage, id, retryPolicy);
            var searchTableDeletion = SafeDelete(_searchTableRepository.DeleteSearchTable(id), logMessage, id, retryPolicy);

            // Wait for all tasks to complete
            var results = await Task.WhenAll(blobDeletion, metadataDeletion, searchTableDeletion);

            return results.All(result => result);
        }

        /// <summary>
        /// Function for completing one of the deletion operations. This method includes retries of the deletions.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the whole document deletion was successful, and false otherwise.
        /// </returns>
        private async Task<bool> SafeDelete(Task deleteTask, string logMessage, string id, AsyncRetryPolicy retryPolicy)
        {
            try
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await deleteTask;
                });
                return true;
            }
            catch (Exception e)
            {
                // TODO: Escalate to manual deletion if an exception was thrown here
                _logger.LogError(e, logMessage, id);
                return false;
            }
        }

        /// <summary>
        /// Function for updating a documents version control properties. This method includes retries of the update.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the update was successful, and false otherwise.
        /// </returns>
        private async Task<bool> SafeUpdateDocumentVersion(Task updateTask, string documentId, string? previousVersionId, string? nextVersionId, string logMessage)
        {
            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
            // the retry attempt number in seconds.
            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            try
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await updateTask;
                });
                return true;
            }
            catch (Exception e)
            {
                // TODO: Escalate to manual update if an exception was thrown here
                _logger.LogError(e, logMessage, documentId, previousVersionId, nextVersionId);
                return false;
            }
        }
    }
}
