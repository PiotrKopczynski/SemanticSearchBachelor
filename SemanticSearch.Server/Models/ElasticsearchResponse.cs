namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class containing the required classes to describe the structure of a Elasticsearch StringResponse class.
    /// Here the attribute names start with small letters to fit the structure
    /// </summary>
    public class ElasticsearchResponse
    {
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
        public SearchResult hits { get; set; }
    }

    public class SearchResult
    {
        public List<Hit> hits { get; set; }
        public Total total { get; set; }
    }

    public class Total
    {
        public int value { get; set; }
    }

    public class Hit
    {
        public string _index { get; set; }
        public string _id { get; set; }
        public double _score { get; set; }
        public SearchTableResult _source { get; set; }
    }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
}
