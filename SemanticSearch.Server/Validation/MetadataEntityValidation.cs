using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace SemanticSearch.Server.Validation
{
    public static class MetadataEntityValidation
    {
        /// <summary>
        /// Function for validating entity properties. The requirement for entity properties is that in contains
        /// a valid id.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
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

        /// <summary>
        /// Function for validating an entity label.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateEntityLabel(string? entityLabel)
        {
            if (string.IsNullOrEmpty(entityLabel))
            {
                throw new ValidationException("The entity label is invalid");
            }
        }

        /// <summary>
        /// Function for validating vertex edge information.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateVertexEdges(List<Dictionary<string, string>>? edges, string[] keys)
        {
            if (edges != null)
            {
                foreach (var edge in edges)
                {
                    foreach (var key in keys)
                    {
                        if (!edge.ContainsKey(key))
                        {
                            throw new ValidationException($"Invalid relationship information! The {key} is missing.");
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
