namespace SemanticSearch.Server.Messages
{
    public class UploadToElastic : ICommand
    {
        public required string DocumentId { get; set; }
        public required string DocumentText { get; set; }
        public required string DocumentInitialText { get; set; }
        public required string Title { get; set; }
    }
}
