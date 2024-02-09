namespace SemanticSearch.Server.Helpers
{
    public interface IStopWordFilter
    {
        void ReadStopWords(string file);
        string? FilterStopWords(string inputText);
    }
}
