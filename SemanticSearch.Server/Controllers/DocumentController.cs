using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using iText.Kernel.Pdf;
using SemanticSearch.Server.DTO;
using Azure.Identity;
using iText.Kernel.Exceptions;
using Aspose.Words;
using System.ComponentModel;
using Gremlin.Net.Driver.Exceptions;
using SemanticSearch.Server.CustomExceptions;
using Azure;
using Elasticsearch.Net;
using SemanticSearch.Server.Validation;
using System.ComponentModel.DataAnnotations;
using System.Reflection;



namespace SemanticSearch.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentController: ControllerBase
    {
        private readonly ILogger<DocumentController> _logger;
        private readonly IAzureStorageService _azureStorageService;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IDocumentService _documentService;
        private readonly ISearchTableRepository _searchTableRepository;

        public DocumentController(ILogger<DocumentController> logger,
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
        /// Endpoint for getting document metadata.
        /// </summary>
        /// <returns>
        /// Returns the graph properties of a document, and labels together with id's of all vertexes that are connected by an edge
        /// to the document. For returned format examples see GetEntityProperties and GetAdjacentVertexLabelAndId documentation.
        /// </returns>
        /// <exception cref="ValidationException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        [HttpGet]
        [Route("GetDocumentMetadata")]

        public async Task<IActionResult>GetDocumentMetadata(string id)
        {
            DocumentValidation.ValidateId(id);

            var documentProperties = await _metadataRepository.GetEntityProperties(id, "document");
            if (documentProperties != null && documentProperties.Count == 0)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "The document metadata for the given id was not found."
                });
            }
            var documentRelations = await _metadataRepository.GetAdjacentVertexLabelAndId(id, "document"); // This can be empty

            // TODO: Decide to handle the exceptions in the middleware or locally.
            return Ok(new {
                DocumentProperties = documentProperties,
                DocumentRelations = documentRelations
            });
        }

        /// <summary>
        /// Endpoint for getting the document file.
        /// </summary>
        /// <returns>
        /// Returns the document file as a FileStreamResult.
        /// </returns>
        /// <exception cref="ValidationException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ResponseException"></exception>
        /// <exception cref="GremlinQueryExecutionException"></exception>
        [HttpGet]
        [Route("GetDocumentFile")]
        public async Task<IActionResult> GetDocumentFile(string id)
        {
            DocumentValidation.ValidateId(id);

            var result = await _azureStorageService.GetBlob(id);
            if (result == null || result.Length == 0)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "The document file for the given id was not found."
                });
            }
            // TODO: Decide to handle the exceptions in the middleware or locally.
            // TODO: Maybe include the file extension.
            // TODO: Check whether it will be a problem to send the file in whole and not in chunks.
            return File(result, "application/octet-stream");
        }



        [HttpPost]
        [Route("UploadDocument")]
        public async Task<IActionResult> UploadDocument([FromForm] IFormFile document, [FromForm] UploadDocumentDTO uploadDocumentDTO)
        {
            // Use this to deserialize a JSON in case we get problems with recieving an UploadDocumentInputDTO FromForm
            //var uploadDocumentInputDTO = JsonConvert.DeserializeObject<UploadDocumentInputDTO>(dto);

            DocumentValidation.ValidateTitle(uploadDocumentDTO.Title);
            DocumentValidation.ValidateDocumentFile(document);
            // Validate the ParentEdges
            MetadataEntityValidation.ValidateVertexEdges(uploadDocumentDTO.ParentEdges, ["fromVertexLabel", "fromVertexId"]);
            // Validate the TagEdges
            MetadataEntityValidation.ValidateVertexEdges(uploadDocumentDTO.ChildEdges, ["toVertexLabel", "toVertexId"]);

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

            // Initialize the dictionary that will store document properties.
            Dictionary<string, object?> documentProperties = [];
            documentProperties["isTextDocument"] = isTextDocument;
            documentProperties["id"] = uuid;
            documentProperties["title"] = uploadDocumentDTO.Title;
            // Add properties for version control
            documentProperties["versionId"] = 1; // An int that will increment by one for each update
            //uploadDocumentInputDTO.DocumentProperties["activeVersionId"] = uuid; // The Id of the newest version Possibly redundant. Use isDepreciated instead
            documentProperties["previousVersionId"] = "";
            documentProperties["nextVersionId"] = "";
            documentProperties["isDepreciated"] = false;
            documentProperties["depreciationDate"] = null;
            /*
            // Set the id, title and version control properties.
            Models.DocumentProperties documentProperties = new()
            {
                IsTextDocument = isTextDocument,
                Uuid = uuid,
                Title = uploadDocumentDTO.Title,
                VersionId = 1,
                PreviousVersionId = null,
                NextVersionId = null,
                IsDepreciated = false,
                DepreciationDate = null
            };*/

            //Upload the document to the Azure Blob Storage.
            try
            {
                await _azureStorageService.UploadBlob(uuid, document);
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

            //Filter the extracted text
            string filteredText = _documentService.FilterStopWords(text);

            // Upload the text and title to Elasticsearch
            SearchTable searchTable = new()
            {
                Id = uuid,
                Title = uploadDocumentDTO.Title,
                Text = filteredText
            };
            try
            {
                await _searchTableRepository.AddSearchTable(searchTable);
            }
            catch (InvalidOperationException)
            {
                _logger.LogError("[DocumentController] InvalidOperationException in UploadDocument: Elasticsearch failed to add the document.");
                return StatusCode(StatusCodes.Status500InternalServerError, "One of the services failed to process the request.");
            }
            catch (ElasticsearchClientException)
            {
                _logger.LogError("[DocumentController] ElasticsearchClientException in UploadDocument: An Elasticsearch client error ocurred.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "One of the data storage services is unavailable.");
            }
            catch (ArgumentException)
            {
                _logger.LogError("[DocumentController] ArgumentException in UploadDocument: Invalid SearchTable information or wrong application settings provided.");
                return BadRequest("Invalid document information provided or wrong application settings.");
            }
            catch (Exception)
            {
                _logger.LogError("[DocumentController] Exception in UploadDocument: Unexpected error ocurred when trying to upload the SearchTable to Elasticsearch");
                return StatusCode(StatusCodes.Status500InternalServerError, "Unexpected error occurred when trying to upload the document.");
            }

            // Create a node in the graph database
            try
            {
                await _metadataRepository.CreateVertex("document", documentProperties);
            }
            catch (KeyNotFoundException)
            {
                _logger.LogError("[DocumentController] KeyNotFoundException in UploadDocument: Failed to create a vertex because no ID was provdided as a property for the document");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to create a unique ID for the document");
            }
            catch (ResponseException)
            {
                _logger.LogError("[DocumentController] ResponseException in UploadDocument: Got an error response from the Gremlin server when trying to create a vertex");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
            }
            catch (GremlinQueryExecutionException)
            {
                _logger.LogError("[DocumentController] GremlinQueryExecutionException in UploadDocument: The Gremlin query to create a vertex failed");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
            }
            catch (InvalidOperationException)
            {
                _logger.LogError("[DocumentController] InvalidOperationException in UploadDocument: The query response from the Gremlin server was null when trying to create a vertex");
                return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
            }
            catch (Exception)
            {
                _logger.LogError("[DocumentController] Exception in UploadDocument: Unexpected error occured when trying to create a vertex in the Gremlin database");
                return BadRequest("Unexpected error occurred when trying to upload the document.");
            }
            // Check whether any parent edges need to be created
            if (uploadDocumentDTO.ParentEdges?.Count > 0)
            {
                // Create the corresponding edges in the graph database
                try
                {
                    foreach (var edge in uploadDocumentDTO.ParentEdges)
                    {
                        // The keys of documentEdges have been checked previously in the method.
                        await _metadataRepository.CreateEdge(edge["fromVertexLabel"], edge["fromVertexId"],
                            "document", uuid);
                    }
                }
                catch (GremlinQueryExecutionException)
                {
                    _logger.LogError("[DocumentController] GremlinQueryExecutionException in UploadDocument: The Gremlin query to create an edge failed");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (ResponseException)
                {
                    _logger.LogError("[DocumentController] ResponseException in UploadDocument: Got an error response from the Gremlin server when trying to create an edge");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (InvalidOperationException)
                {
                    _logger.LogError("[DocumentController] InvalidOperationException in UploadDocument: The query response from the Gremlin server was null when trying to create an edge");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (Exception)
                {
                    _logger.LogError("[DocumentController] Exception in UploadDocument: Unexpected error occured when trying to create an edge in the Gremlin database");
                    return BadRequest("Unexpected error ocurred when trying to upload the document.");
                }
            }
            // Check whether any tag edges need to be created
            if (uploadDocumentDTO.ChildEdges?.Count > 0)
            {
                // Create the corresponding edges in the graph database
                try
                {
                    foreach (var edge in uploadDocumentDTO.ChildEdges)
                    {
                        // The keys of documentEdges have been checked previously in the method.
                        await _metadataRepository.CreateEdge("document", uuid, edge["toVertexLabel"], edge["toVertexId"]);
                    }
                }
                catch (GremlinQueryExecutionException)
                {
                    _logger.LogError("[DocumentController] GremlinQueryExecutionException in UploadDocument: The Gremlin query to create an edge failed");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (ResponseException)
                {
                    _logger.LogError("[DocumentController] ResponseException in UploadDocument: Got an error response from the Gremlin server when trying to create an edge");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (InvalidOperationException)
                {
                    _logger.LogError("[DocumentController] InvalidOperationException in UploadDocument: The query response from the Gremlin server was null when trying to create an edge");
                    return StatusCode(StatusCodes.Status500InternalServerError, "The server failed to upload data to one of the services.");
                }
                catch (Exception)
                {
                    _logger.LogError("[DocumentController] Exception in UploadDocument: Unexpected error occured when trying to create an edge in the Gremlin database");
                    return BadRequest("Unexpected error ocurred when trying to upload the document.");
                }
            }
            return Ok(uuid);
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

        [HttpPatch]
        [Route("DeleteDocumentProperty")]
        public async Task<IActionResult> DeleteDocumentProperty(string id, string propertyName, string newValue)
        {
            throw new NotImplementedException();
        }

        [HttpDelete]
        [Route("DeleteDocument")]
        public async Task<IActionResult> DeleteDocument(string id)
        {
            throw new NotImplementedException();
        }

        [HttpGet]
        [Route("GeneratePdf")]
        public async Task<PdfDocument>GeneratePdf(string id)
        {
            throw new NotImplementedException();
        }

        [HttpPost]
        [Route("TestVertexCreation")]
        public async Task<IActionResult> TestVertexCreation(string label, [FromBody] Dictionary<string, object?> properties)
        {
            // Endpoint for testing the creation of a vertex
            try
            {
                await _metadataRepository.CreateVertex(label, properties);
                return Ok("success!");
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Vertex creation failed for the label: {label}, properties: {properties}. Error message: {Message}", label, properties, e.Message);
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
