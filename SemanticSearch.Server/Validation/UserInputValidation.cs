using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;

namespace SemanticSearch.Server.Validation
{
    /// <summary>
    /// Static class for collecting methods used to validate user input.
    /// </summary>
    public static class UserInputValidation
    {
        /// <summary>
        /// Function for validating the document file.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateDocumentFile(IFormFile document)
        {
            if (document == null)
            {
                throw new ValidationException("The uploaded document is null");
            }
            // Set a max size for uploaded documents. The max size is currently the same as the max size for a MS word document
            if (document.Length > 536870912)
            {
                throw new ValidationException("The uploaded document is too large");
            }
        }

        /// <summary>
        /// Function for validating the id.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateId(string id)
        {
            // TODO: In the future maybe also check format if we set such requirements for the id.
            if (string.IsNullOrEmpty(id))
            {
                throw new ValidationException($"The given id is null or empty");
            }
        }

        /// <summary>
        /// Function for validating the title.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateDocumentTitle(string title)
        {
            // TODO: In the future maybe also check format if we set such requirements for the title.
            if (string.IsNullOrEmpty(title))
            {
                throw new ValidationException($"The given id is null or empty");
            }
        }

        /// <summary>
        /// Function for validating an entity label.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateEntityLabel(string entityLabel)
        {
            if (string.IsNullOrEmpty(entityLabel))
            {
                throw new ValidationException("The entity label is null or empty");
            }
            else if (entityLabel == "document") {
                throw new ValidationException("The entity label can not be document!");
            }
        }

        /// <summary>
        /// Function for validating that the edge information is not null or empty.
        /// </summary>
        /// <exception cref="ValidationException"></exception>
        public static void ValidateEdgeInformation(object? edgeInformation)
        {
            if (edgeInformation != null)
            {
                foreach (var property in edgeInformation.GetType().GetProperties())
                {
                    object? value = property.GetValue(edgeInformation);
                    if (string.IsNullOrEmpty((string?)value)) { throw new ValidationException("Invalid edge information"); };
                }
            }
        }
    }
}
