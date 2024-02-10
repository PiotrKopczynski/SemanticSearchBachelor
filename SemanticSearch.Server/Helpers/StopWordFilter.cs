using Microsoft.Extensions.Logging.Configuration;

namespace SemanticSearch.Server.Helpers
{
    public class StopWordFilter : IStopWordFilter
    {

        private static HashSet<string>? _stopWordSet;
        private readonly ILogger<StopWordFilter> _logger;

        public StopWordFilter(ILogger<StopWordFilter> logger)
        {
            _logger = logger;
            ReadStopWords("StopWordList-ENG-NO.txt");
        }

        public void ReadStopWords(string file)
        {
            // Unordered list of unique words.
            _stopWordSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string[] stopWordsArray = File.ReadAllLines(file);
                // Use UnionWith to make the addition in bulk and not one by one.
                _stopWordSet.UnionWith(stopWordsArray);

            }
            catch (Exception e)
            {
                _logger.LogError("[StopWordFiltering] Error reading text file: {file}. Error message: {Message}", file, e.Message);
            }
        }

        public string FilterStopWords(string inputText)
        {
            if (_stopWordSet == null)
            {
                _logger.LogWarning("[StopWordFiltering] The HashSet containing the stop words is null.");
                return inputText;
            }
            try
            {
                // Split the input string into words 
                string[] words = inputText.Split(new[] { ' ', '\t', '\n', '\r', '.', ',', ';', ':', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);

                var filteredWords = new List<string>();
                foreach (string word in words)
                {
                    if (_stopWordSet != null && !_stopWordSet.Contains(word.ToLower())) // Make the method case insensitive
                    {
                        filteredWords.Add(word);
                    }
                }

                // Append the words back into a string and return it
                return string.Join(" ", filteredWords);
            }
            catch (Exception e)
            {
                _logger.LogError("[StopWordFiltering] FilterStopWords failed. Error message: {Message}", e.Message);
                return inputText;
            }
        }

    }
}
