using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace SemanticSearch.Server.Validation
{
    public static class MetadataEntityValidation
    {
        public static void ValidateEntityProperties(Dictionary<string, object?> entityProperties)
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

        public static void ValidateEntityLabel(string? entityLabel)
        {
            if (string.IsNullOrEmpty(entityLabel))
            {
                throw new ValidationException("The entity label is invalid");
            }
        }

        public static void ValidateEntityEdges(List<Dictionary<string, string>>? entityEdges)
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
            else
            {
                throw new ValidationException("Relationship information is null");
            }
        }
    }
}
