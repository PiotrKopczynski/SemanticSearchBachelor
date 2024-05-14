using Gremlin.Net.Driver;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace SemanticSearch.Server.Validation
{
    /// <summary>
    /// Static class for collecting methods used to validate user input.
    /// </summary>
    public static class InputValidation
    {
        /// <summary>
        /// Function for validating the document file.
        /// </summary>
        public static ValidationResult ValidateDocumentFile(IFormFile document)
        {
            if (document == null)
            {
                return new ValidationResult(false, "The uploaded document is null");
            }
            // Set a max size for uploaded documents. The max size is currently the same as the max size for a MS word document
            if (document.Length > 536870912)
            {
                return new ValidationResult(false, "The uploaded document is too large");
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating the id.
        /// </summary>
        public static ValidationResult ValidateId(string? id)
        {
            // TODO: In the future maybe also check format if we set such requirements for the id.
            if (string.IsNullOrEmpty(id))
            {
                return new ValidationResult(false,  "The given id is null or empty");
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating the title.
        /// </summary>
        public static ValidationResult ValidateDocumentTitle(string title)
        {
            // TODO: In the future maybe also check format if we set such requirements for the title.
            if (string.IsNullOrEmpty(title))
            {
                return new ValidationResult(false, "The given title is null or empty");
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating the entity name.
        /// </summary>
        public static ValidationResult ValidateEntityName(string name)
        {
            // TODO: In the future maybe also check format if we set such requirements for the entity name property.
            if (string.IsNullOrEmpty(name))
            {
                return new ValidationResult(false, "The given title is null or empty");
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating an entity label.
        /// </summary>
        public static ValidationResult ValidateEntityLabel(string entityLabel)
        {
            if (string.IsNullOrEmpty(entityLabel))
            {
                return new ValidationResult(false, "The entity label is null or empty");
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating that the edge information is not null or empty.
        /// </summary>
        public static ValidationResult ValidateEdgeInformation(object? edgeInformation)
        {
            if (edgeInformation != null)
            {
                foreach (var property in edgeInformation.GetType().GetProperties())
                {
                    object? value = property.GetValue(edgeInformation);
                    if ((value is string && string.IsNullOrEmpty((string?)value)) || value is null) { return new ValidationResult(false, $"Invalid edge information for edge: {property}"); };
                }
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating a list containig edge information.
        /// </summary>
        public static ValidationResult ValidateEdgeList(object? edgeList)
        {
            if (edgeList != null && edgeList is IList)
            {
                foreach (var edge in (IEnumerable)edgeList)
                {
                    var validationResult = ValidateEdgeInformation(edge);
                    if (!validationResult.IsValid)
                    {
                        return validationResult;
                    }
                }
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating a datetime string.
        /// </summary>
        public static ValidationResult ValidateDateString(string? dateString)
        {
            if (dateString != null)
            {
                bool isValid = DateTime.TryParseExact(
                dateString,
                "yyyy-MM-ddTHH:mm:ssZ",
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out _
                );

                if (!isValid)
                {
                    return new ValidationResult(false, $"The provided date: {dateString} is of invalid format.");
                }
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating a list containig ids.
        /// </summary>
        public static ValidationResult ValidateIdList(List<string>? idList)
        {
            if (idList?.Count > 0)
            {
                foreach(string id in idList)
                {
                    if (string.IsNullOrEmpty(id))
                    {
                        return new ValidationResult(false, "One of the provided ids is null or empty.");
                    }
                }
            }
            return ValidationResult.Success;
        }

        public static ValidationResult ValidateVersion(int version)
        {
            if (version <= 0)
            {
                return new ValidationResult(false, "The version can not be zero or negative");
            }
            else
            {
                return ValidationResult.Success;
            }
        }

        /// <summary>
        /// Function for validating the <paramref name="pageNumber"/> and <paramref name="pageSize"/> for pagination.
        /// </summary>
        public static ValidationResult ValidatePagination(int pageNumber, int pageSize)
        {
            if (pageNumber < 1)
            {
                return new ValidationResult(false, "Page number must be greater than 0.");
            }

            if (pageSize < 1)
            {
                return new ValidationResult(false, "Page size must be greater than 0.");
            }

            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating that a dictionary does not contain keys that are null.
        /// </summary>
        public static ValidationResult ValidateDictionaryKeys(Dictionary<string, object?>? dictionary)
        {
            if (dictionary != null)
            {
                foreach (var key in dictionary.Keys)
                {
                    if (key == null)
                    {
                        return new ValidationResult(false, "One of the keys in the dictionary is null.");
                    }
                }
            }
            return ValidationResult.Success;
        }

        /// <summary>
        /// Function for validating that a RelatedVertices object contains related vertices that the logged in user can filter upon.
        /// Currently this means that if RelatedVertices contains any location-vertices, they are related to the permitted business,
        /// and that if RelatedVertices contains a business, it matches the permittedBusiness. <paramref name="permittedBusiness"/> is 
        /// the id of the permitted business for that user.
        /// </summary>
        public static ValidationResult ValidateRelatedVertices(string permittedBusiness, ResultSet<dynamic>? premittedLocationIdsResultSet, List<VertexIdentificator>? relatedVertices)
        {
            if (permittedBusiness != "all" && relatedVertices != null)
            {
                foreach (var vertexIdentificator in relatedVertices) 
                {
                    if (vertexIdentificator.Label == "location")
                    {
                        // Check that the location vertex is permitted
                        if (premittedLocationIdsResultSet == null || premittedLocationIdsResultSet.Count == 0)
                        {
                            return new ValidationResult(false, $"You do not have the permission to filter on the location with the id; {vertexIdentificator.Id}.");
                        }
                        else if (!premittedLocationIdsResultSet.Any(id => id == vertexIdentificator.Id))
                        {
                            return new ValidationResult(false, $"You do not have the permission to filter on the location with the id; {vertexIdentificator.Id}.");
                        }
                    }
                    else if (vertexIdentificator.Label == "business")
                    {
                        if (vertexIdentificator.Id != permittedBusiness)
                        {
                            return new ValidationResult(false, $"You do not have the permission to filter on the business with the id; {vertexIdentificator.Id}.");
                        }
                    }
                }
            }
            return ValidationResult.Success;
        }
    }
}
