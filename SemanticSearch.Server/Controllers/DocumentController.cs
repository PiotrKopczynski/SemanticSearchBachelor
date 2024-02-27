using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using iText.Kernel.Pdf;
using SemanticSearch.Server.DTO;
using Gremlin.Net.Structure;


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

        [HttpGet]
        [Route("GetDocument")]
        public async Task<IActionResult> GetDocument(string id)
        {
            try
            {
                var result = await _azureStorageService.GetBlob(id, "images");
                if (result == null)
                {
                    return BadRequest("Image retrieval failed");
                }
                // Create a FileStream to write the stream data to a file
                using (var fileStream = System.IO.File.Create("result.png"))
                {
                    await result.CopyToAsync(fileStream);
                }
                return Ok("Upload successful");
            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image retrieval failed for the image. Error message: {Message}", e.Message);
                return BadRequest("Image retrieval failed with an exception");
            }
        }



        [HttpPost]
        [Route("UploadDocument")]
        public async Task<IActionResult> UploadDocument(IFormFile document, [FromForm] UploadDocumentInputDTO uploadDocumentInputDTO)
        {
            if (document == null)
            {
                _logger.LogError("[DocumentController] The uploaded document is null");
                return BadRequest("The uploaded document is null");
            }

            // Set a max size for uploaded documents. The max size is currently the same as the max size for a MS word document
            if (document.Length > 536870912)
            {
                _logger.LogError("[DocumentController] The uploaded document is too large");
                return BadRequest("The uploaded document is too large");
            }

            // TODO: Maybe check the uploaded file for embedded scripts?
            string text;
            bool isTextDocument;
            try
            {
                (text, isTextDocument) = await _documentService.textFromDocument(document);

                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogError("[DocumentController] Could not find any text in the provided document");
                    return BadRequest("Could not find any text in the provided document");
                }
            }
            // Legg til flere catches for spesifike exceptions
            catch (Exception e)
            {
                _logger.LogError("[DocumentController] textFromDocument() returned an exception: {e}", e.Message);
                return BadRequest($"Failed to read any text from the document {e.Message}");
            }

            string uuid = Guid.NewGuid().ToString();

            try
            {
                using Stream documentStream = document.OpenReadStream();
                await _azureStorageService.UploadBlob(uuid, documentStream);
            }
            catch (Exception)
            {

                throw;
            }

            uploadDocumentInputDTO.documentProperties["isTextDocument"] = isTextDocument;
            uploadDocumentInputDTO.documentProperties["id"] = isTextDocument;

            string filteredText;
            try
            {
                filteredText = _documentService.FilterStopWords(text);
            }
            catch (Exception)
            {

                throw;
            }

            // Add error handling that checks that the title key exists in the dictionary
            string title = uploadDocumentInputDTO.documentProperties["title"].ToString();
     

            SearchTable searchTable = new SearchTable
            {
                Id = uuid,
                Title = title,
                Text = filteredText
            };

            try
            {
                // Use the IndexResponse object for error handling.
                var result = await _searchTableRepository.AddSearchTable(searchTable);
            }
            catch (Exception)
            {

                throw;
            }

            try
            {
                await _metadataRepository.CreateVertex("document", uploadDocumentInputDTO.documentProperties);
            }
            catch (Exception)
            {

                throw;
            }

            try
            {
                foreach (var edge in uploadDocumentInputDTO.documentEdges)
                {
                    // Add error handling that checks if keys exist
                    await _metadataRepository.CreateEdge(edge["fromVertexLabel"], edge["fromVertexId"],
                        edge["toVertexLabel"], edge["toVertexId"]);
                }
            }
            catch (Exception)
            {

                throw;
            }


            throw new NotImplementedException();
            return Ok("Success!");
            // This method will overwrite an existing blob if the ID matches an existing blob.
            /*/
            try
            {
            
                  
                    
                  
                  Add error handling
                  Add database rollbacks in case of errors
                 }
                */

            /*
            //using FileStream stream = new FileStream("test.png", FileMode.Open); This opens a local file.

            // Check the image file.
            if (image == null || image.Length == 0) 
            {
                return BadRequest("No image was provided.");
            }
            if (string.IsNullOrEmpty(title))
            {
                return BadRequest("Invalid title.");
            }
            // Using defines a scope for disposable objects.
            using (var stream = new MemoryStream())
            {
                await image.CopyToAsync(stream);
                // Resetting the memory stream position to the beginning to ensure that the entire content of the stream is sent to the storage.
                stream.Position = 0;
                //In the future the id will be obtained from indexing the searchtable
                var result = await _azureStorageService.UploadBlob("sgsdgg", "images", stream);
                if (result)
                {
                    return Ok(result);
                }
                else
                {
                    return BadRequest("Image upload failed");
                }
            }

        }
        catch (Exception e)
        {
            _logger.LogError("[ImageController] Image addition failed for the image. Error message: {Message}", e.Message);
            return BadRequest("Image upload resulted in an exception.");
        }*/
        }

        [HttpPatch]
        [Route("UpdateDocument")]
        public async Task<IActionResult> UpdateDocument(string id)
        {
            throw new NotImplementedException();
        }

        [HttpDelete]
        [Route("DeleteDocument")]
        public async Task<IActionResult> DeleteDocument(string id)
        {
            // TODO: Add code for deleting the corresponding pdf and searchtable.
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("Invalid id");
                }
                var result = await _azureStorageService.DeleteBlob(id, "images");
                if (result)
                {
                    return Ok(result);
                }
                else
                {
                    return BadRequest("Image deletion failed");
                }

            }
            catch (Exception e)
            {
                _logger.LogError("[ImageController] Image deletion failed for the id: {id}. Error message: {Message}", id, e.Message);
                return BadRequest("Image deletion failed");
            }
        }

        [HttpGet]
        [Route("GeneratePdf")]
        public async Task<PdfDocument>GeneratePdf(string id)
        {
            throw new NotImplementedException();
        }

        [HttpPost]
        [Route("TestVertexCreation")]
        public async Task<IActionResult> TestVertexCreation(string label, [FromBody] Dictionary<string, object> properties)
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
