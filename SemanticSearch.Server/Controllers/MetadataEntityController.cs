using Gremlin.Net.Driver.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.DTO;
using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection.Emit;
using System.Text.Json;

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
            ValidateEntityLabel(label);

            var result = await _metadataRepository.SearchEntitiesById(label, searchString);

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
            ValidateEntityLabel(metadataEntityDTO.EntityLabel);
            // Check that EntityEdges contain the necessary keys
            ValidateEntityEdges(metadataEntityDTO.EntityEdges);

            // Check for the required id property.
            // Note: The id corresponds to the name of an entity that is not a document.
            ValidateEntityProperties(metadataEntityDTO.EntityProperties);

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
                        resultMessage = "Failed to create the document";
                        throw;
                    }
                }
            }

            return Ok(resultMessage);
        }

        private static void ValidateEntityProperties(Dictionary<string, object?> entityProperties)
        {
            if (!entityProperties.TryGetValue("id", out object? id)) // Use TryGetValue to avoid looking up the key twice
            {
                throw new ValidationException("No name was provided for the entity");
            }
            if (id == null)
            {
                throw new ValidationException("The name value is null");
            }
            if (id is JsonElement jsonElement)
            {
                if (jsonElement.ValueKind != JsonValueKind.String)
                {
                    throw new ValidationException("The name value is not a string");
                }
            }
            else if (id is not string)
            {
                throw new ValidationException("The name value is not a string");
            }
        }

        private static void ValidateEntityLabel(string? entityLabel)
        {
            if (string.IsNullOrEmpty(entityLabel))
            {
                throw new ValidationException("The entity label is invalid");
            }
        }

        private static void ValidateEntityEdges(List<Dictionary<string, string>>? entityEdges)
        {
            if (entityEdges != null)
            {
                string[] keys = ["fromVertexLabel", "fromVertexId", "toVertexLabel", "toVertexId"];
                foreach (var edge in entityEdges)
                {
                    foreach (var key in keys)
                    {
                        if (!edge.ContainsKey(key))
                        {
                            throw new ValidationException("Invalid relationship information");
                        }
                    }
                }
            }
        }
    }

}
