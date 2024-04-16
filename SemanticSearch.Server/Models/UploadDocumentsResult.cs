using SemanticSearch.Server.DTO;

namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class representing the data returned by the UploadDocuments endpoint.
    /// </summary>
    public class UploadDocumentsResult
    {
        public int UploadedCount { get; set; }
        public int FailedUploadsCount { get; set; }
        public List<UploadDocumentDTO>? FailedUploadDocumentDTO { get; set; }
        public double TotalDelay { get; set; }
    }
}
