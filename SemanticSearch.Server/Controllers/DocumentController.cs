using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using SemanticSearch.Server.Messages;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Validation;
using Polly;
using Gremlin.Net.Driver;
using SemanticSearch.Server.ExceptionHandling;
using Newtonsoft.Json;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SemanticSearch.Server.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentController : ControllerBase
    {
        private readonly ILogger<DocumentController> _logger;
        private readonly IBlobStorageRepository _blobStorageRepository;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IDocumentService _documentService;
        private readonly ISearchTableRepository _searchTableRepository;
        private readonly IMessageSession _messageSession;
        private readonly IExceptionHandler _exceptionHandler;
        private readonly IUserPermissionsService _userPermissionsService;

        public DocumentController(ILogger<DocumentController> logger,
            IBlobStorageRepository blobStorageRepository,
            IMetadataRepository metadataRepository,
            IDocumentService documentService,
            ISearchTableRepository searchTableRepository,
            IMessageSession messageSession,
            IExceptionHandler exceptionHandler,
            IUserPermissionsService userPermissionsService)
        {
            _logger = logger;
            _blobStorageRepository = blobStorageRepository;
            _metadataRepository = metadataRepository;
            _documentService = documentService;
            _searchTableRepository = searchTableRepository;
            _messageSession = messageSession;
            _exceptionHandler = exceptionHandler;
            _userPermissionsService = userPermissionsService;
        }

        /// <summary>
        /// Endpoint for getting document metadata.
        /// </summary>
        /// <returns>
        /// Returns the graph properties of a document, and labels together with id's of all vertexes that are connected by an edge
        /// to the document. For returned format examples see GetEntityProperties and GetAdjacentVertexLabelAndId documentation.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Retrieval succesful with the results in the body.
        /// - 400: The provided <paramref name="id"/> is invalid.
        /// - 404: The document metadata was not found for the given <paramref name="id"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpGet]
        [Route("GetDocumentMetadata")]
        public async Task<IActionResult> GetDocumentMetadata(string id)
        {
            // TODO: Check that the user has permissions to view the data in this document.
            // Validate the input
            var idValidationResult = InputValidation.ValidateId(id);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:GetDocumentMetadata input given was id: {id}.";

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var documentProperties = await _metadataRepository.GetEntityProperties(id, "document");
                if (documentProperties == null || documentProperties.Count == 0)
                {
                    return NotFound("The document metadata for the given id was not found.");
                }
                var documentRelations = await _metadataRepository.GetAdjacentVertexProperties(id, "document"); // This can be empty

                return Ok(new DocumentMetadataResult
                {
                    DocumentProperties = documentProperties,
                    DocumentRelations = documentRelations
                });
            }, logMessage, id);
        }

        /// <summary>
        /// Endpoint for getting the document file.
        /// </summary>
        /// <returns>
        /// Returns the document file as a FileStreamResult.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Retrieval succesful with the results in the body.
        /// - 400: The provided <paramref name="id"/> is invalid.
        /// - 404: The document file was not found for the given <paramref name="id"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpGet]
        [Route("GetDocumentFile")]
        public async Task<IActionResult> GetDocumentFile(string id)
        {
            // TODO: Check that the user has permissions to view the data in this document.
            // Validate the input
            var idValidationResult = InputValidation.ValidateId(id);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:GetDocumentFile input given was id: {id}.";

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var result = await _blobStorageRepository.GetBlob(id);
                if (result.Stream == null || result.Stream.Length == 0)
                {
                    _logger.LogWarning("The result of GetBlob returned a null or empty blob for the blobID: {id}.", id);
                    return NotFound("The document file for the given id was not found.");
                }

                // TODO: Check whether it will be a problem to send the file in whole and not in chunks.
                return File(result.Stream, result.ContentType);
            }, logMessage, id);
        }


        /// <summary>
        /// Endpoint for uploading a document.
        /// To make the endpoint work using postman, change the uploadDocumentDTO input to a string called dto, and uncomment the second line of
        /// the endpoint.
        /// </summary>
        /// <returns>
        /// Returns the id of the created document.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Retrieval successful with the results in the body.
        /// - 400: The provided <paramref name="document"/> or pars of <paramref name="uploadDocumentDTO"/> were invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPost]
        [Route("UploadDocument")]
        public async Task<IActionResult> UploadDocument([FromForm] IFormFile document, [FromForm] UploadDocumentDTO uploadDocumentDTO)
        {
            // Use this to deserialize a JSON in case we get problems with recieving an UploadDocumentDTO FromForm
            //var uploadDocumentDTO = JsonConvert.DeserializeObject<UploadDocumentDTO>(dto);

            var validationResults = new[]
            {
                InputValidation.ValidateDocumentTitle(uploadDocumentDTO.Title),
                InputValidation.ValidateDocumentFile(document),
                // Validate the ParentEdges
                InputValidation.ValidateEdgeList(uploadDocumentDTO.ParentEdges),
                // Validate the ChildEdges
                InputValidation.ValidateEdgeList(uploadDocumentDTO.ChildEdges)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            string logMessage = "The DocumentController:UploadDocument input given was uploadDocumentDTO: {uploadDocumentDTO}.";

            // TODO: Maybe check the uploaded file for embedded scripts?
            string text;
            bool isTextDocument;

            // Extract text from the document
            var textFromDocumentResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                (text, isTextDocument) = await _documentService.TextFromDocument(document);

                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogError("[DocumentController] Could not find any text in the provided document");
                    return BadRequest("Could not find any text in the provided document");
                }
                return Ok((text, isTextDocument));
            }, logMessage, uploadDocumentDTO);

            // If the result is not an OkObjectResult, something went wrong.
            if (textFromDocumentResult is not OkObjectResult okObjectResult)
            {
                return textFromDocumentResult;
            }

            // Retrieve the text and isTextDocument from the okObjectResult
            if (okObjectResult.Value is ValueTuple<string, bool> tuple)
            {
                (text, isTextDocument) = tuple;
            }
            else
            {
                _logger.LogError("There was an error casting ObjectResult.Value to Tuple<string, bool> in DocumentController:UploadDocument." +
                    " The input given was uploadDocumentDTO: {uploadDocumentDTO}.", uploadDocumentDTO);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occurred.");
            }

            // Reduce the amount of words in the text for the current implementation of semantic search
            text = LimitWordsInText(text);

            //Generate the document id
            string uuid = Guid.NewGuid().ToString();
            // Generate the version id
            string versionId = Guid.NewGuid().ToString();
            Claim? userIdClaim = User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier");
            Claim? userEmailClaim = User.FindFirst("preferred_username");
            Claim? userGivenNameClaim = User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname");
            Claim? userSurnameClaim = User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname");

            if (userIdClaim == null || string.IsNullOrEmpty(userIdClaim.Value) ||
                userEmailClaim == null || string.IsNullOrEmpty(userEmailClaim.Value) ||
                userGivenNameClaim == null || string.IsNullOrEmpty(userGivenNameClaim.Value) ||
                userSurnameClaim == null || string.IsNullOrEmpty(userSurnameClaim.Value))
            {
                return new ObjectResult("Failed to retrieve user information.")
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }

            // Set the id, title, owner information and version control properties.
            DocumentProperties documentProperties = new()
            {
                Id = uuid,
                IsTextDocument = isTextDocument,
                Title = uploadDocumentDTO.Title,
                VersionId = versionId,
                Version = 1,
                PreviousVersionId = null,
                NextVersionId = null,
                IsDepreciated = false,
                DepreciationDate = null,
                CreationDate = DateTime.UtcNow.ToString("MM-dd"),
                CreationTimestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                OwnerId = userIdClaim.Value,
                OwnerEmail = userEmailClaim.Value,
                OwnerName = userGivenNameClaim.Value + " " + userSurnameClaim.Value
            };

            //Extract the start of the text for displaying with the search results
            string initialText;
            if (text.Length <= 100)
            {
                initialText = text;
            }
            else
            {
                initialText = text[..100];
            }
            //Filter the extracted text
            //string filteredText = _documentService.FilterStopWords(text);

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of the retry attempt number in seconds.
            var retryPolicy = Policy.Handle<Exception>().WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            //Upload the document file first
            var uploadBlobResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await _blobStorageRepository.UploadBlob(uuid, document);
                });
                return Ok(); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, uploadDocumentDTO);

            if (uploadBlobResult is not OkResult)
            {
                return uploadBlobResult;
            }

            // Start a saga for upload to elasticsearch and the graph database
            await _messageSession.SendLocal(new UploadDocument
            {
                DocumentId = uuid,
                DocumentText = text,
                DocumentInitialText = initialText,
                DocumentProperties = documentProperties,
                ParentEdges = uploadDocumentDTO.ParentEdges,
                ChildEdges = uploadDocumentDTO.ChildEdges,
                IsUpdate = false
            });

            return Ok(uuid);
        }

        /// <summary>
        /// Endpoint for uploading several document files provided in a zip-file in parallel.
        /// </summary>
        /// <returns>
        /// Returns the count of successfull document uploads, the count of failed document uploads, 
        /// and the UploadDocumentDTO's of the documents that failed to upload.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Returns the upload results.
        /// - 400: The provided zipFile and list of UploadDocumentDTO's did not have the same length.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPost]
        [Route("UploadDocuments")]
        [Authorize(Policy = "Admin")]
        [RequestSizeLimit(5_000_000_000)]
        public async Task<IActionResult> UploadDocuments([FromForm] UploadDocumentsDTO dto)
        {
            List<UploadDocumentDTO>? uploadDocumentDTOs;
            // Read the text file containing the UploadDocumentDTO's in JSON format.
            using (var reader = new StreamReader(dto.DTOsFile.OpenReadStream()))
            {
                var json = await reader.ReadToEndAsync();
                uploadDocumentDTOs = JsonConvert.DeserializeObject<List<UploadDocumentDTO>>(json);
            }

            double totalDelay = 0;

            // Extract files from the ZIP file and start a new task for each file
            var tasks = new List<Task<(IActionResult Result, UploadDocumentDTO DTO)>>(); // Define the return variables of each upload task

            int fileCount = dto.DocumentFiles.Count;
            int DTOCount = uploadDocumentDTOs != null ? uploadDocumentDTOs.Count : 0;
            if (fileCount != DTOCount)
            {
                return BadRequest($"The number of DTOs must be the same as the number of files. " +
                    $"The number of files was:{fileCount}. The number of DTO's was: {DTOCount}");
            }

            int i = 0;
            var stopwatch = Stopwatch.StartNew();
            int counter = 0;

            foreach (var file in dto.DocumentFiles)
            {
                if  (uploadDocumentDTOs != null)
                {
                    var uploadDocumentDTO = uploadDocumentDTOs[i++];

                    tasks.Add(Task.Run(async () => (await UploadDocument(file, uploadDocumentDTO), uploadDocumentDTO)));

                    counter++;
                    if (counter >= 10) // Have a limiter on number of units each second just in case
                    {
                        counter = 0;
                        var elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                        if (elapsedSeconds < 1)
                        {
                            var delay = 1 - elapsedSeconds;
                            totalDelay += delay;
                            await Task.Delay(TimeSpan.FromSeconds(delay));
                        }
                        stopwatch = Stopwatch.StartNew();
                    }
                    await Task.Delay(50);
                }
            }

            // Wait for all tasks to complete
            var results = await Task.WhenAll(tasks);
            // Count the number of failed uploads
            int failedCount = results.Count(result => !(result.Result is OkObjectResult || result.Result is OkResult));
            // Get the uploadDocumentDTO of the failed uploads for information
            var failedUploadDTOList = results.Where(result => !(result.Result is OkObjectResult || result.Result is OkResult))
                .Select(result => result.DTO).ToList();

            return Ok(new UploadDocumentsResult
            {
                UploadedCount = results.Length - failedCount,
                FailedUploadsCount = failedCount,
                FailedUploadDocumentDTO = failedUploadDTOList,
                TotalDelay = totalDelay
            });
        }

        /// <summary>
        /// Endpoint for uploading a updated document file of an exsisting document.
        /// Uploads the document as a new document to all databases.
        /// Sets the correct version control properties for the old and new document.
        /// </summary>
        /// <returns>
        /// Returns the id of the new updated document.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Retrieval successful with the results in the body.
        /// - 400: The provided input was invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpPatch]
        [Route("UpdateDocumentFile")]
        public async Task<IActionResult> UpdateDocumentFile([FromForm] IFormFile document, [FromForm] UpdateDocumentDTO updateDocumentDTO)
        {

            // Use this to deserialize a JSON in case we get problems with recieving an UploadDocumentDTO FromForm
            //var updateDocumentDTO = JsonConvert.DeserializeObject<UpdateDocumentDTO>(dto);

            var validationResults = new[]
            {
                InputValidation.ValidateId(updateDocumentDTO.DocumentProperties.Id),
                InputValidation.ValidateId(updateDocumentDTO.DocumentProperties.VersionId),
                InputValidation.ValidateVersion(updateDocumentDTO.DocumentProperties.Version),
                InputValidation.ValidateDocumentTitle(updateDocumentDTO.DocumentProperties.Title),
                InputValidation.ValidateDocumentFile(document),
                InputValidation.ValidateEdgeList(updateDocumentDTO.ParentEdges),
                InputValidation.ValidateEdgeList(updateDocumentDTO.ChildEdges)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // Check user permissions
            var checkOwnershipResult = await _userPermissionsService.CheckOwnership(updateDocumentDTO.DocumentProperties.OwnerId, "DocumentController:UpdateDocumentFile", User, _metadataRepository);

            // If the result is not an OkResult, something went wrong.
            if (checkOwnershipResult is not OkResult)
            {
                return checkOwnershipResult;
            }


            string logMessage = "The DocumentController:UpdateDocumentFile input given was DTO: {updateDocumentDTO}.";

            // TODO: Maybe check the uploaded file for embedded scripts?
            string text;
            bool isTextDocument;

            // Extract text from the document
            var textFromDocumentResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                (text, isTextDocument) = await _documentService.TextFromDocument(document);

                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogError("[DocumentController] Could not find any text in the provided document");
                    return BadRequest("Could not find any text in the provided document");
                }
                return Ok((text, isTextDocument));
            }, logMessage, updateDocumentDTO);

            // If the result is not an OkObjectResult, something went wrong.
            if (textFromDocumentResult is not OkObjectResult okObjectResult)
            {
                return textFromDocumentResult;
            }

            // Retrieve the text and isTextDocument from the okObjectResult
            if (okObjectResult.Value is ValueTuple<string, bool> tuple)
            {
                (text, isTextDocument) = tuple;
            }
            else
            {
                _logger.LogError("There was an error casting ObjectResult.Value to Tuple<string, bool> in DocumentController:UpdateDocumentFile." +
                    " The input given was DTO: {dto}.", updateDocumentDTO);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occurred.");
            }

            // Generate document id for updated document
            string uuid = Guid.NewGuid().ToString();

            // Modify and use the previous documents properties as properties for updated document
            updateDocumentDTO.DocumentProperties.PreviousVersionId = updateDocumentDTO.DocumentProperties.Id;
            updateDocumentDTO.DocumentProperties.Id = uuid;
            updateDocumentDTO.DocumentProperties.IsTextDocument = isTextDocument;
            updateDocumentDTO.DocumentProperties.Version++;
            updateDocumentDTO.DocumentProperties.CreationTimestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

            // Extract the start of the text for displaying with the search results
            string initialText;
            if (text.Length <= 100)
            {
                initialText = text;
            }
            else
            {
                initialText = text[..100];
            }
            //Filter the extracted text
            string filteredText = _documentService.FilterStopWords(text);

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of the retry attempt number in seconds.
            var retryPolicy = Policy.Handle<Exception>().WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            // Update the document file first
            var uploadBlobResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await _blobStorageRepository.UploadBlob(uuid, document);
                });
                return Ok(); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, uuid);

            if (uploadBlobResult is not OkResult)
            {
                return uploadBlobResult;
            }

            // Start a saga for updating the document in Elasticsearch and Gremlin database
            await _messageSession.SendLocal(new UploadDocument
            {
                DocumentId = uuid,
                DocumentInitialText = initialText,
                DocumentText = filteredText,
                DocumentProperties = updateDocumentDTO.DocumentProperties,
                ParentEdges = updateDocumentDTO.ParentEdges,
                ChildEdges = updateDocumentDTO.ChildEdges,
                IsUpdate = true
            });

            return Ok(uuid);
        }

        /// <summary>
        /// Endpoint for deleting all versions of a document from each database.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: All documents were successfully deleted.
        /// - 207: Some documents failed to delete or were only partially deleted.
        /// - 400: The provided <paramref name="versionId"/> is invalid.
        /// - 404: No documents were found for the provided <paramref name="versionId"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteAllDocumentVersions")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> DeleteAllDocumentVersions(string versionId)
        {
            // Validate the input
            var idValidationResult = InputValidation.ValidateId(versionId);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DeleteController:DeleteAllDocumentVersions input given was id: {id}.";
            ResultSet<dynamic>? documentIds;
            // Get the id's of documents that share the versionId
            var vertexIdListResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var documentIds = await _metadataRepository.GetIdByLabelAndProperty("document", "versionId", versionId);
                if (documentIds?.Count == 0)
                {
                    return NotFound("No documents found for the given version.");
                }
                return Ok(documentIds); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, versionId);

            // If the result is not a OkObjectResult, something went wrong.
            if (vertexIdListResult is not OkObjectResult okObjectResult)
            {
                return vertexIdListResult;
            }
            // Retrieve the documentIds from the OkObjectResult
            documentIds = okObjectResult.Value as ResultSet<dynamic>;

            List<Task<bool?>> versionDeletions = [];

            // Start the version deletions
#pragma warning disable CS8602 // Here we supress the dereference of a possibly null reference warning because we have already checked that documentIds is not null.
            foreach (var id in documentIds) // documentIds can not be null here
            {
                versionDeletions.Add(DeleteDocument(id));
            }
#pragma warning restore CS8602 // Dereference of a possibly null reference.

            // Wait for all deletions to complete
            var results = await Task.WhenAll(versionDeletions);

            if (results.Any(result => result == null || !result.GetValueOrDefault()))
            {
                var failedIds = documentIds.Where((id, index) => results[index] == null || !results[index].GetValueOrDefault()).Select(id => id.ToString()).ToList();
                string failedIdsString = string.Join(", ", failedIds);
                return StatusCode(StatusCodes.Status207MultiStatus, $"Some documents failed to delete or were partially deleted. " +
                    $"The id's of documents that failed to delete or were partially deleted are: {failedIdsString}");
            }

            return Ok("All documents were successfully deleted.");
        }

        /// <summary>
        /// Endpoint for deleting a single version of a document from each database.
        /// </summary>
        /// <returns>
        /// Returns the search results in the form:
        /// [{"id": "id1","title": "title1","initialText": ""initialText1}, {"id": "id2","title": "title2","initialText": "initialText2"}]
        /// </returns>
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
        public async Task<IActionResult> DeleteDocumentVersion(string documentId, string? previousVersionId, string? nextVersionId, string? ownerId = null)
        {

            // Validate the input
            var idValidationResult = InputValidation.ValidateId(documentId);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            // Check user permissions
            var checkOwnershipResult = await _userPermissionsService.CheckOwnership(ownerId, "DeleteController:DeleteDocumentVersion", User, _metadataRepository);

            // If the result is not an OkResult, something went wrong.
            if (checkOwnershipResult is not OkResult)
            {
                return checkOwnershipResult;
            }

            string logMessage = "The DeleteController:DeleteDocumentVersion input given was documentId: {documentId}, " +
                "previousVersionId: {previousVersionId}, nextVersionId: {nextVersionId}.";

            // Check that the document exists to ensure that the provided version ids are correct since there is no way
            // of knowing from the update function whether the document that you tried to update existed.
            var vertexExistsResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                bool exists = await _metadataRepository.VertexExistsByPropertyAndLabel("id", documentId, "document");
                if (!exists)
                {
                    return NotFound("No document was found for the provided id");
                }
                return Ok();
            }, logMessage, documentId, previousVersionId, nextVersionId);

            // If the result is not a OkResult, something went wrong.
            if (vertexExistsResult is not OkResult)
            {
                return vertexExistsResult;
            }

            Dictionary<string, object> properties = [];
            bool bothDocumentVersionsUpdated = true;

            // Update the version control information of the next and previous versions of the documents
            if (!string.IsNullOrEmpty(previousVersionId) && !string.IsNullOrEmpty(nextVersionId))// The document has a next and previour version
            {
                // Start the update of the previous version
                properties["nextVersionId"] = nextVersionId;
                var previousDocumentUpdated = await _exceptionHandler.SafeUpdateDocumentVersion(() => _metadataRepository.SetEntityProperties("document", previousVersionId, properties),
                    logMessage, documentId, previousVersionId, nextVersionId);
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
                bothDocumentVersionsUpdated = await _exceptionHandler.SafeUpdateDocumentVersion(() => _metadataRepository.SetEntityProperties("document", nextVersionId, properties),
                    logMessage, documentId, previousVersionId, nextVersionId);

            }
            else if (!string.IsNullOrEmpty(previousVersionId)) // The document is the newest and has an old version
            {
                properties["nextVersionId"] = "";
                properties["isDepreciated"] = false;
                properties["depreciationDate"] = "";
                bool updated = await _exceptionHandler.SafeUpdateDocumentVersion(() => _metadataRepository.SetEntityProperties("document", previousVersionId, properties),
                    logMessage, documentId, previousVersionId, nextVersionId);
                if (!updated)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "The version control update failed. The document was not deleted.");
                }
            }
            else if (!string.IsNullOrEmpty(nextVersionId))// The document is the oldest version
            {
                properties["previousVersionId"] = "";
                bool updated = await _exceptionHandler.SafeUpdateDocumentVersion(() => _metadataRepository.SetEntityProperties("document", nextVersionId, properties),
                logMessage, documentId, previousVersionId, nextVersionId);
                if (!updated)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, "The version control update failed. The document was not deleted.");
                }
            }

            var result = await DeleteDocument(documentId);

            if (!bothDocumentVersionsUpdated)
            {
                if (result == false)
                {
                    return StatusCode(StatusCodes.Status207MultiStatus, "The document was only partially deleted, " +
                    "and the newer version of the deleted document was not updated properly.");
                }
                if (result == null)
                {
                    return StatusCode(StatusCodes.Status207MultiStatus, "The document deletion failed, " +
                                    "and the newer version of the deleted document was not updated properly.");
                }
                else
                {
                    return StatusCode(StatusCodes.Status207MultiStatus, "The newer version of the deleted document was not updated properly.");
                }
            }
            if (result == false)
            {
                return StatusCode(StatusCodes.Status207MultiStatus, "The document was only partially deleted.");
            }
            if (result == null)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "The document deletion failed.");
            }

            return Ok("Success!");
        }

        /// <summary>
        /// Endpoint for searching documents. If the <paramref name="pageNumber"/> and <paramref name="pageSize"/> parameters go out of the
        /// scope of the search results, an empty array will be returned. The <paramref name="semanticSearch"/> parameters specifies if semantic
        /// search should be used. If it is false, normal keyword search will be used.
        /// </summary>
        /// <returns>
        /// An object contaning a <see cref="SearchTableResult"/> which comprises of the Id, Title and InitialText of the document, in addition to the total cound
        /// of document that matched the search.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: No errors occured and the search results were returned..
        /// - 400: One of the provided ids is invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// </remarks>
        [HttpPost]
        [Route("SearchDocuments")]
        public async Task<IActionResult> SearchDocuments(string? searchString, [FromBody] SearchDTO? searchDTO = null, bool semanticSearch = true, int pageNumber = 1, int pageSize = 10)
        {
            // Validate the pagination variables
            var paginationValidationResult = InputValidation.ValidatePagination(pageNumber, pageSize);

            if (!paginationValidationResult.IsValid)
            {
                return BadRequest(paginationValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:SearchDocuments retrieval of user permissions failed for the user with claims: {claims}.";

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

            // Define the related vertex list representing the businesses that the user has access to
            List<VertexIdentificator>? permittedBusinessIdentificators = [];
            // Fill this list for non-admin users
            if (businessId != "all")
            {
                permittedBusinessIdentificators.Add(new VertexIdentificator
                {
                    Id = businessId,
                    Label = "business"
                });
            }

            logMessage = "The DocumentController:SearchDocuments input given was searchString: {searchString}, searchDTO: {searchDTO}.";
            if (searchDTO == null || searchDTO.IsEmpty())  // Perform search without filters
            {
                List<string> idList = [];
                if (businessId != "all")
                {
                    // Filter the documents first based on user permissions
                    ResultSet<dynamic>? documentIds;
                    var filterSearchResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                    {
                        var documentIds = await _metadataRepository.FilterSearch("document", permittedBusinessIdentificators, null, null,
                            null, null);
                        return Ok(documentIds);
                    }, logMessage, searchString, searchDTO);

                    // If the result is not a OkObjectResult, something went wrong.
                    if (filterSearchResult is not OkObjectResult result)
                    {
                        return filterSearchResult;
                    }
                    // Retrieve the documentIds from the okObjectResult
                    documentIds = result.Value as ResultSet<dynamic>;

                    // Check if no documents match the filters
                    if (documentIds == null || documentIds.Count == 0)
                    {
                        return Ok(new List<SearchTableResult>());
                    }

                    idList = documentIds.ToList().Cast<string>().ToList();
                }

                // Perform the search
                return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                {
                    if (semanticSearch)
                    {
                        var result = await _searchTableRepository.SemanticSearch(searchString, idList, pageNumber, pageSize);
                        if (result == null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        else
                        {
                            try
                            {
                                var elasticsearchResponse = System.Text.Json.JsonSerializer.Deserialize<ElasticsearchResponse>(result.Body) ?? new ElasticsearchResponse();
                                var searchTableResults = elasticsearchResponse.hits.hits.Select(h => h._source).ToList();
                                return Ok(new SearchDocumentsResult
                                {
                                    DocumentList = searchTableResults,
                                    SearchResultCount = elasticsearchResponse.hits.total.value
                                });
                            }
                            catch (Exception e)
                            {
                                _logger.LogError("DocumentController:SemanticSearchDocuments: There was an error deserializing the Elasticsearch response. " +
                                    "The input was searchString: {searchString}, searchDTO: {searchDTO}. Error message: {Message}", searchString, searchDTO, e.Message);
                                return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                            }
                        }
                    }
                    else {
                        var result = await _searchTableRepository.Search(searchString, idList, pageNumber, pageSize);
                        if (result == null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        if (!result.IsValid || result.ServerError != null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        if (result.TimedOut)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "The search was timed out.");
                        }
                        else
                        {
                            return Ok(new SearchDocumentsResult
                            {
                                DocumentList = result.Documents.ToList(),
                                SearchResultCount = result.Total
                            });
                        }
                    } 
                }, logMessage, searchString, searchDTO);
            }
            else // Perform search with filters 
            {
                // Validate input in searchDTO
                var validationResults = new[]
                {
                    InputValidation.ValidateDateString(searchDTO.FromDate),
                    InputValidation.ValidateDateString(searchDTO.ToDate),
                    InputValidation.ValidateIdList(searchDTO.TagIds),
                    InputValidation.ValidateDictionaryKeys(searchDTO.DocumentPropertyFilters)
                };

                // Check the validation results
                foreach (var validationResult in validationResults)
                {
                    if (!validationResult.IsValid)
                    {
                        return BadRequest(validationResult.ErrorMessage);
                    }
                }

                if (businessId != "all" && searchDTO.RelatedVertices != null && searchDTO.RelatedVertices.Count > 0)
                {
                    // Retrieve the permitted location id's for the user.
                    var userPermittedLocationsResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                    {
                        var locationIds = await _metadataRepository.GetLocationsRelatedToBusinessIds(businessId);
                        if (locationIds != null)
                        {
                            return Ok(locationIds);
                        }
                        return BadRequest("Could not retrieve the permissions of the user. Contact an administrator for help.");
                    }, "", User.Claims);

                    // If the result is not a OkObjectResult, something went wrong.
                    if (userPermittedLocationsResult is not OkObjectResult userPermittedLocationsOkObjectResult)
                    {
                        return userPermittedLocationsResult;
                    }
                    // Retrieve the locationIds from the okObjectResult
                    ResultSet<dynamic>? locationIdsResultSet = userPermittedLocationsOkObjectResult.Value as ResultSet<dynamic>;

                    // Validate the related vertices
                    var relatedVerticesValidationResult = InputValidation.ValidateRelatedVertices(businessId, locationIdsResultSet, searchDTO.RelatedVertices);

                    if (!relatedVerticesValidationResult.IsValid)
                    {
                        return BadRequest(relatedVerticesValidationResult.ErrorMessage);
                    }
                }

                // Replace the empty RelatedVertices attribute of a non admin user with vertices that the user has permissions to
                if (businessId != "all" && (searchDTO.RelatedVertices == null || searchDTO.RelatedVertices.Count == 0))
                {
                    searchDTO.RelatedVertices = permittedBusinessIdentificators;
                }
                // Get the id's of documents that share the versionId
                var filterSearchResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                {
                    var documentIds = await _metadataRepository.FilterSearch("document", searchDTO.RelatedVertices,
                        searchDTO.FromDate, searchDTO.ToDate,
                        searchDTO.DocumentPropertyFilters, searchDTO.TagIds);
                    return Ok(documentIds); // Return empty Ok if the code ran successfully but does not return anything.
                }, logMessage, searchString, searchDTO);

                // If the result is not a OkÒbjectResult, something went wrong.
                if (filterSearchResult is not OkObjectResult okObjectResult)
                {
                    return filterSearchResult;
                }
                // Retrieve the documentIds from the okObjectResult
                ResultSet<dynamic>? documentIds = okObjectResult.Value as ResultSet<dynamic>;

                // Check if no documents match the filters
                if (documentIds == null || documentIds.Count == 0)
                {
                    return Ok(new List<SearchTableResult>());
                }

                return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                {
                    if (semanticSearch)
                    {
                        var result = await _searchTableRepository.SemanticSearch(searchString, documentIds.ToList().Cast<string>().ToList(), pageNumber, pageSize);
                        if (result == null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        else
                        {
                            try
                            {
                                var elasticsearchResponse = System.Text.Json.JsonSerializer.Deserialize<ElasticsearchResponse>(result.Body) ?? new ElasticsearchResponse();
                                var searchTableResults = elasticsearchResponse.hits.hits.Select(h => h._source).ToList();
                                return Ok(new SearchDocumentsResult
                                {
                                    DocumentList = searchTableResults,
                                    SearchResultCount = elasticsearchResponse.hits.total.value
                                });
                            }
                            catch (Exception e)
                            {
                                _logger.LogError("DocumentController:SemanticSearchDocuments: There was an error deserializing the Elasticsearch response. " +
                                    "The input was searchString: {searchString}, searchDTO: {searchDTO}. Error message: {Message}", searchString, searchDTO, e.Message);
                                return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                            }
                        }
                    }
                    else
                    {
                        var result = await _searchTableRepository.Search(searchString, documentIds.ToList().Cast<string>().ToList(), pageNumber, pageSize);
                        if (result == null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        if (!result.IsValid || result.ServerError != null)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Document search resulted in a server error.");
                        }
                        if (result.TimedOut)
                        {
                            _logger.LogError(logMessage, searchString, searchDTO);
                            return StatusCode(StatusCodes.Status500InternalServerError, "The search was timed out.");
                        }
                        else
                        {
                            return Ok(new SearchDocumentsResult
                            {
                                DocumentList = result.Documents.ToList(),
                                SearchResultCount = result.Total
                            });
                        }
                    }  
                }, logMessage, searchString, searchDTO);
            }
        }

        /// <summary>
        /// Function for deleting a document from the databases. The deletion tasks will be done in parallel.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the whole document deletion was successful, and false otherwise.
        /// </returns>
        private async Task<bool?> DeleteDocument(string id)
        {
            string logMessage = "One of the deletion tasks in DeleteController:DeleteDocument has failed." +
                " Escalation needed. The input given was id: {id}.";

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
            // the retry attempt number in seconds.
            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            // Start the deletion tasks
            var blobDeletion = _exceptionHandler.SafeDelete(() => _blobStorageRepository.DeleteBlob(id), logMessage, id, retryPolicy);
            var metadataDeletion = _exceptionHandler.SafeDelete(() => _metadataRepository.DeleteVertex(id, "document"), logMessage, id, retryPolicy);
            var searchTableDeletion = _exceptionHandler.SafeDelete(() => _searchTableRepository.DeleteSearchTable(id), logMessage, id, retryPolicy);

            // Wait for all tasks to complete
            var results = await Task.WhenAll(blobDeletion, metadataDeletion, searchTableDeletion);

            // Check whether all deletions failed
            if (results.All(result => result == false))
            {
                return null;
            }

            return results.All(result => result);
        }

        /// <summary>
        /// Endpoint for generating and returning a PDF text file from an image file with text
        /// </summary>
        /// <returns>
        /// Returns the PDF file as a FileStreamResult.
        /// </returns>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: Generation of PDF successful with the results in the body.
        /// - 400: The provided <paramref name="id"/> is invalid for generating a PDF.
        /// - 404: The document file was not found for the given <paramref name="id"/>.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpGet]
        [Route("GeneratePDF")]
        public async Task<IActionResult> GeneratePdf(string id)
        {
            // Validate the input
            var idValidationResult = InputValidation.ValidateId(id);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:GeneratePdf input given was id: {id}.";

            return await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var result = await _blobStorageRepository.GetBlob(id);

                var documentStream = result.Stream;

                if (documentStream == null || documentStream.Length == 0)
                {
                    _logger.LogWarning("The result of GetBlob returned an empty blob for the blobID: {id}.", id);
                    return NotFound("The document file for the given id was not found.");
                }

                var pdf = await _documentService.GeneratePDF(documentStream, result.ContentType);

                // TODO: Check whether it will be a problem to send the file in whole and not in chunks.
                return File(pdf, "application/pdf");
            }, logMessage, id);
        }

        /// <summary>
        /// Endpoint for deleting documents that were uploaded in a given time interval.
        /// </summary>
        /// <remarks>
        /// This method can return the following HTTP status codes:
        /// - 200: All documents were successfully deleted, or no documents were found within the interval.
        /// - 207: Some documents failed to delete or only partially deleted.
        /// - 400: The provided <paramref name="fromDate"/> or <paramref name="toDate"/> are invalid.
        /// - 408: The request timed out.
        /// - 500: An unexpected server error occurred.
        /// - 503: A service was unavailable.
        /// </remarks>
        [HttpDelete]
        [Route("DeleteDocumentsInTimeInterval")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> DeleteDocumentsInTimeInterval(string fromDate, string toDate)
        {
            //Validation
            var validationResults = new[]
            {
                InputValidation.ValidateDateString(fromDate),
                InputValidation.ValidateDateString(toDate)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            string logMessage = "The DocumentController:DeleteDocumentsInTimeInterval input given was fromDate: {fromDate}, toDate: {toDate}.";

            ResultSet<dynamic>? documentIds;
            // Get the id's of documents that will be deleted
            var filterSearchResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
            {
                var documentIds = await _metadataRepository.FilterSearch("document", null, fromDate, toDate,
                    null, null);
                return Ok(documentIds); // Return empty Ok if the code ran successfully but does not return anything.
            }, logMessage, fromDate, toDate);

            // If the result is not a OkObjectResult, something went wrong.
            if (filterSearchResult is not OkObjectResult okObjectResult)
            {
                return filterSearchResult;
            }
            // Retrieve the documentIds from the OkObjectResult
            documentIds = okObjectResult.Value as ResultSet<dynamic>;

            // Check if no documents match the filters
            if (documentIds == null || documentIds.Count == 0)
            {
                return Ok("No documents were found that were created in the given time interval.");
            }

            List<Task<bool?>> versionDeletions = [];

            var stopwatch = Stopwatch.StartNew();
            int counter = 0;
            double totalDelay = 0;
            // Start the document deletions
            foreach (var id in documentIds) // documentIds can not be null here
            {
                versionDeletions.Add(DeleteDocument(id));
                counter++;
                if (counter >= 100)
                {
                    counter = 0;
                    var elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                    if (elapsedSeconds < 1)
                    {
                        var delay = 1 - elapsedSeconds;
                        totalDelay += delay;
                        await Task.Delay(TimeSpan.FromSeconds(delay));
                    }
                    stopwatch = Stopwatch.StartNew();
                }
                await Task.Delay(25);
            }

            // Wait for all deletions to complete
            var results = await Task.WhenAll(versionDeletions);

            if (results.Any(result => result == null || !result.GetValueOrDefault()))
            {
                var failedIds = documentIds.Where((id, index) => results[index] == null || !results[index].GetValueOrDefault()).Select(id => id.ToString()).ToList();
                string failedIdsString = string.Join(", ", failedIds);
                return StatusCode(StatusCodes.Status207MultiStatus, $"Some documents failed to delete or were partially deleted. " +
                    $"The id's of documents that failed to delete or were partially deleted are: {failedIdsString}. The total delay was: {totalDelay}");
            }

            return Ok($"All documents were successfully deleted. The total delay was: {totalDelay}");
        }

        /// <summary>
        /// Function for getting the content type of a file based on the <paramref name="fileName"/>.
        /// </summary>
        /// <returns>
        /// A string value that is the content type of the input file.
        /// </returns>
        private static string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".png" => "image/png",
                ".jpeg" => "image/jpeg",
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".txt" => "text/plain",
                _ => "application/octet-stream",
            };
        }

        /// <summary>
        /// Function for reducing the number of words in a string. This is part of the current temporary semantic search solution
        /// where text cannot exceed the amount of words that the E5 model is capable of creating an embedding for.
        /// </summary>
        /// <returns>
        /// Returns either the same text, or the text that has had the amount of words reduced.
        /// </returns>
        private static string LimitWordsInText(string text)
        {
            // The line below uses regex to find words separated by any whitespace characters including spaces, newlines and tabs
            var words = Regex.Split(text, @"\s+");
            if (words.Length <= 330)
            {
                return text;
            }
            else
            {
                return string.Join(' ', words.Take(330));
            }
        }
    }
}
