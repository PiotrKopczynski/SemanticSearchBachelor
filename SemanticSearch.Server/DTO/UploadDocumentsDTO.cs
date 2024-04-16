using Microsoft.AspNetCore.Mvc;

namespace SemanticSearch.Server.DTO
{
    /// <summary>
    /// A class defining the Data Transfer Object received from the frontend for the upload of multiple documents.
    /// This class helps swagger load the endpoints correctly.
    /// </summary>
    public class UploadDocumentsDTO
    {
        // A zip file containing the document files to upload
        //[FromForm(Name = "zipFile")]
        //public required IFormFile ZipFile { get; set; }
        [FromForm(Name = "DocumentFiles")]
        public required List<IFormFile> DocumentFiles { get; set; }
        //A text file containing a JSON array containing UploadDocumentDTO's corresponding to the documents.
        [FromForm(Name = "DTOsFile")]
        public required IFormFile DTOsFile { get; set; }
    }
}
