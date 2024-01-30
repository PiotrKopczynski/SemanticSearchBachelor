namespace SemanticSearch.Server.Models
{
    public class Document
    {
        public int commonID { get; set; }
        public int? idOfNewer { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;

    }
}
