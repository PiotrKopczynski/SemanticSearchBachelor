using Azure.AI.Vision.ImageAnalysis;
using Azure;

namespace SemanticSearch.Server.Services
{
    /// <summary>
    /// Service used for perfoming OCR with Azure AI ImageAnalysis
    /// </summary>
    public class ImageAnalysisService : IImageAnalysisService
    {
        private readonly ILogger<ImageAnalysisService> _logger;
        private readonly string? _apiKey;
        private readonly string? _apiEndpoint;
        private readonly ImageAnalysisClient _ocrClient;

        public ImageAnalysisService(ILogger<ImageAnalysisService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _apiKey = configuration["ImageAnalysis:APIKey"];
            _apiEndpoint = configuration["ImageAnalysis:Url"];

            if (_apiKey != null && _apiEndpoint != null)
            {
                // Try to create a client towards the ImageAnalysis API
                _ocrClient = new ImageAnalysisClient(new Uri(_apiEndpoint), new AzureKeyCredential(_apiKey));
            }
            else
            {
                _logger.LogError("[ImageAnalysisService] Could not find the configuration 'ImageAnalysis:Url' or 'ImageAnalysis:APIKey'");
                throw new InvalidOperationException("Could not find the configuration 'ImageAnalysis:Url' or 'ImageAnalysis:APIKey'");
            }
        }

        public async Task<ImageAnalysisResult> PerformOCR(Stream imageStream)
        {
            ImageAnalysisResult result = _ocrClient.Analyze(BinaryData.FromStream(imageStream), VisualFeatures.Read, new ImageAnalysisOptions { GenderNeutralCaption = true });

            return await Task.FromResult(result);
        }
    }
}

