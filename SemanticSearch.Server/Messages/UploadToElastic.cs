namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command for uploading a document to Elasticsearch
    /// </summary>
    public class UploadToElastic : ICommand
    {
        public required string DocumentId { get; set; }
        public required string DocumentText { get; set; }
        public required string DocumentInitialText { get; set; }
        public required string Title { get; set; }
    }
}
