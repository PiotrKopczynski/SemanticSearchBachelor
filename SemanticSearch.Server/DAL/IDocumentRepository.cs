using iText.Kernel.Pdf;
using Nest;

namespace SemanticSearch.Server.DAL
{
    public interface IDocumentRepository
    {
        Task<PdfDocument> GetDocument(string id, bool getPreviousVersions);
        Task<IndexResponse> UploadDocument(PdfDocument document);
        Task<bool> DeleteDocument(string id);
    }
}
