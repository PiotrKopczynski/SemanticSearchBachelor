using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace SemanticSearch.Server.Validation
{
    public static class DocumentValidation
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
        public static void ValidateTitle(string title)
        {
            // TODO: In the future maybe also check format if we set such requirements for the title.
            if (string.IsNullOrEmpty(title))
            {
                throw new ValidationException($"The given id is null or empty");
            }
        }
    }
}
