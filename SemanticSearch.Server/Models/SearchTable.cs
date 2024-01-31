namespace SemanticSearch.Server.Models
{
    public class SearchTable
    {
        public int commonID { get; set; }
        public int? idOfNewer { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Contents { get; set; } = string.Empty;
    }
}
