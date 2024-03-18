using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using SemanticSearch.Server.Messages;
using iText.Kernel.Pdf;
using SemanticSearch.Server.DTO;
using Azure.Identity;
using iText.Kernel.Exceptions;
using Aspose.Words;
using System.ComponentModel;
using Gremlin.Net.Driver.Exceptions;
using SemanticSearch.Server.CustomExceptions;
using Azure;
using SemanticSearch.Server.Validation;
using System.ComponentModel.DataAnnotations;
using Polly;
using System.Reflection;
using Gremlin.Net.Driver;
using System.Reflection.Emit;
using System.Security.Authentication;
using Aspose.Words.Themes;
using Newtonsoft.Json;
using Gremlin.Net.Structure;



namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentController : ControllerBase
    {
        private readonly ILogger<DocumentController> _logger;
        private readonly IAzureStorageService _azureStorageService;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IDocumentService _documentService;
        private readonly ISearchTableRepository _searchTableRepository;
        private readonly IMessageSession _messageSession;

        public DocumentController(ILogger<DocumentController> logger,
            IAzureStorageService azureStorageService,
            IMetadataRepository metadataRepository,
            IDocumentService documentService,
            ISearchTableRepository searchTableRepository,
            IMessageSession messageSession)
        {
            _logger = logger;
            _azureStorageService = azureStorageService;
            _metadataRepository = metadataRepository;
            _documentService = documentService;
            _searchTableRepository = searchTableRepository;
            _messageSession = messageSession;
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
            // Validate the input
            var idValidationResult = UserInputValidation.ValidateId(id);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:GetDocumentMetadata input given was id: {id}.";

            try
            {
                var documentProperties = await _metadataRepository.GetEntityProperties(id, "document");
                if (documentProperties?.Count == 0)
                {
                    return NotFound("The document metadata for the given id was not found.");
                }
                var documentRelations = await _metadataRepository.GetAdjacentVertexLabelAndId(id, "document"); // This can be empty

                return Ok(new
                {
                    DocumentProperties = documentProperties,
                    DocumentRelations = documentRelations
                });
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }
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
            // Validate the input
            var idValidationResult = UserInputValidation.ValidateId(id);

            if (!idValidationResult.IsValid)
            {
                return BadRequest(idValidationResult.ErrorMessage);
            }

            string logMessage = "The DocumentController:GetDocumentFile input given was id: {id}.";

            try
            {
                var result = await _azureStorageService.GetBlob(id);
                if (result?.Length == 0)
                {
                    _logger.LogWarning("The result of GetBlob returned an empty blob for the blobID: {id}.", id);
                    return NotFound("The document file for the given id was not found.");
                }
                // TODO: Maybe include the file extension.
                // TODO: Check whether it will be a problem to send the file in whole and not in chunks.
                return File(result, "application/octet-stream");
            }
            catch (RequestFailedException e)
            {
                _logger.LogError(e, logMessage, id);
                if (e.Status == 404)
                {
                    return NotFound("The document file for the given id was not found.");
                }
                return StatusCode(StatusCodes.Status500InternalServerError, "A service failes to process the request."); ;
            }
            catch (AuthenticationException e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "A service was unavailable while processing the search request.");
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status408RequestTimeout, "The request to one of the services timed out.");
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected server error occured.");
            }
        }


        /// <summary>
        /// Endpoint for uploading a document.
        /// To make the endpoint work using postman, change the uploadDocumentDTO input to a string called dto, and uncomment the second line of
        /// the endpoint.
        /// </summary>
        /// <returns>
        /// Returns the id of the created document.
        /// </returns>
        [HttpPost]
        [Route("UploadDocument")]
        public async Task<IActionResult> UploadDocument([FromForm] IFormFile document, [FromForm] UploadDocumentDTO uploadDocumentDTO)
        {
            // Use this to deserialize a JSON in case we get problems with recieving an UploadDocumentInputDTO FromForm
            //var uploadDocumentDTO = JsonConvert.DeserializeObject<UploadDocumentDTO>(dto);

            var validationResults = new[]
            {
                UserInputValidation.ValidateDocumentTitle(uploadDocumentDTO.Title),
                UserInputValidation.ValidateDocumentFile(document),
                // Validate the ParentEdges
                UserInputValidation.ValidateEdgeList(uploadDocumentDTO.ParentEdges),
                // Validate the ChildEdges
                UserInputValidation.ValidateEdgeList(uploadDocumentDTO.ChildEdges)
            };

            foreach (var validationResult in validationResults)
            {
                if (!validationResult.IsValid)
                {
                    return BadRequest(validationResult.ErrorMessage);
                }
            }

            // TODO: Maybe check the uploaded file for embedded scripts?
            string text;
            bool isTextDocument;
            // Extract text from the document
            try
            {
                (text, isTextDocument) = await _documentService.textFromDocument(document);

                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogError("[DocumentController] Could not find any text in the provided document");
                    return BadRequest("Could not find any text in the provided document");
                }
            }
            catch (PdfException)
            {
                _logger.LogError("[DocumentController] PdfException in UploadDocument: The uploaded PDF document is invalid");
                return BadRequest("The uploaded PDF document is invalid");
            }
            catch (LicenseException)
            {
                _logger.LogError("[DocumentController] LicenseException in UploadDocument: The service for reading text from MS Word documents is unavailable");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "The service for reading text from MS Word documents is unavailable");
            }
            catch (AuthenticationFailedException)
            {
                _logger.LogError("[DocumentController] AuthenticationFailedException in UploadDocument: The service for extracting text from image documents is unavailable");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "The service for extracting text from image documents is unavailable");
            }
            catch (HttpRequestException)
            {
                _logger.LogError("[DocumentController] HttpRequestException in UploadDocument: The service for extracting text from image documents is unavailable");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "The service for extracting text from image documents is unavailable");
            }
            catch (UnsupportedFileFormatException)
            {
                _logger.LogError("[DocumentController] UnsupportedFileFormatException in UploadDocument: The format of the uploaded MS Word document is not supported");
                return BadRequest("The format of the uploaded MS Word document is not supported");
            }
            catch (ArgumentException)
            {
                _logger.LogError("[DocumentController] ArgumentException in UploadDocument: The uploaded document is invalid");
                return BadRequest("The uploaded document is invalid");
            }
            catch (NotSupportedException)
            {
                _logger.LogError("[DocumentController] NotSupportedException in UploadDocument: The uploaded document is invalid");
                return BadRequest("The uploaded document is invalid");
            }
            catch (FileNotFoundException)
            {
                _logger.LogError("[DocumentController] FileNotFoundException in UploadDocument: Could not read the uploaded document from disk");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server could not read the uploaded document from disk");
            }
            catch (Exception)
            {
                _logger.LogError("[DocumentController] Exception in UploadDocument: Failed to extract text from the uploaded document");
                return BadRequest("Failed to extract text from the uploaded document");
            }

            //Generate the document id
            string uuid = Guid.NewGuid().ToString();
            // Generate the version id
            string versionId = Guid.NewGuid().ToString();

            // Set the id, title and version control properties.
            Models.DocumentProperties documentProperties = new()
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
                LastUpdatedTimestamp = DateTime.UtcNow.ToString("o"),
                CreationTimestamp = DateTime.UtcNow.ToString("o")
            };

            //Filter the extracted text
            string filteredText = _documentService.FilterStopWords(text);

            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of the retry attempt number in seconds.
            var retryPolicy = Policy.Handle<Exception>().WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            try
            {
                await retryPolicy.ExecuteAsync(async () =>
                {
                    await _azureStorageService.UploadBlob(uuid, document);
                });
            }
            catch (RequestFailedException)
            {
                _logger.LogError("[DocumentController] RequestFailedException in UploadDocument: Request to Azure Storage service failed.");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server could not upload the data to one of the services.");
            }
            catch (ArgumentException)
            {
                _logger.LogError("[DocumentController] ArgumentException in UploadDocument: Invalid document information or wrong application settings provided.");
                return BadRequest("Invalid document information provided or wrong application settings.");
            }
            catch (AuthenticationFailedException)
            {
                _logger.LogError("[DocumentController] AuthenticationFailedException in UploadDocument: Authentication to the AzureBlobService failed.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Authentication to one of the services failed.");
            }
            catch (IOException)
            {
                _logger.LogError("[DocumentController] IOException in UploadDocument: Encountered an error while reading the file or writing to stream.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Encountered an error while reading the file or writing to stream.");
            }
            catch (Exception)
            {
                _logger.LogError("[DocumentController] Exception in UploadDocument: Unexpected error ocurred when trying to upload the document to Azure Blob Storage");
                return StatusCode(StatusCodes.Status500InternalServerError, "Unexpected error occurred when trying to upload the document.");
            }

            await _messageSession.SendLocal(new UploadDocument
            {
                DocumentId = uuid,
                DocumentText = filteredText,
                DocumentProperties = documentProperties,
                ParentEdges = uploadDocumentDTO.ParentEdges,
                ChildEdges = uploadDocumentDTO.ChildEdges
            });

            return Ok($"Uploading document with id: {uuid}");
        }

        [HttpPatch]
        [Route("UpdateDocumentFile")]
        public async Task<IActionResult> UpdateDocumentFile(string id, [FromForm] IFormFile document)
        {
            throw new NotImplementedException();
        }

        [HttpPatch]
        [Route("UpdateDocumentProperty")]
        public async Task<IActionResult> UpdateDocumentProperty(string id, string propertyName, string newValue)
        {
            throw new NotImplementedException();
        }


        

        [HttpGet]
        [Route("GeneratePdf")]
        public async Task<PdfDocument> GeneratePdf(string id)
        {
            throw new NotImplementedException();
        }

        [HttpPost]
        [Route("TestVertexCreation")]
        public async Task<IActionResult> TestVertexCreation(string label, [FromBody] EntityProperties entityProperties)
        {
            // Endpoint for testing the creation of a vertex
            try
            {
                await _metadataRepository.CreateVertex(label, entityProperties);
                return Ok("success!");
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Vertex creation failed for the label: {label}, properties: {properties}. Error message: {Message}", label, entityProperties, e.Message);
                return BadRequest("Vertex addition resulted in an exception.");
            }
        }

        [HttpPost]
        [Route("TestEdgeCreation")]
        public async Task<IActionResult> TestEdgeCreation(string fromVertexLabel, string fromVertexId, string toVertexLabel, string toVertexId)
        {
            // Endpoint for testing the creation of a vertex
            try
            {
                await _metadataRepository.CreateEdge(fromVertexLabel, fromVertexId, toVertexLabel, toVertexId);
                return Ok("success!");
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Edge creation failed for the fromVertexLabel: {fromVertexLabel}, " +
                    "fromVertexId: {fromVertexId}, toVertexLabel: {toVertexLabel}, toVertexId: {toVertexId}. " +
                    "Error message: {Message}", fromVertexLabel, fromVertexId, toVertexLabel, toVertexId, e.Message);
                return BadRequest("Vertex addition resulted in an exception.");
            }
        }
    }
}
