using Azure.AI.Vision.ImageAnalysis;
using Azure;

namespace SemanticSearch.Server.Services
{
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
                try
                {
                    // Try to create a client towards the ImageAnalysis API
                    _ocrClient = new ImageAnalysisClient(new Uri(_apiEndpoint), new AzureKeyCredential(_apiKey));
                    _logger.LogInformation("Successfully created the ImageAnalysis client");
                }
                catch (Exception e)
                {
                    throw new InvalidOperationException($"Failed to create the ImageAnalysis client: {e.Message}");
                };
            }
            else
            {
                throw new InvalidOperationException("Could not find the configuration 'ImageAnalysis:Url' or 'ImageAnalysis:APIKey'");
            }
        }

        public async Task<ImageAnalysisResult> PerformOCR(IFormFile image)
        {

            try
            {
                // Create a read stream from the file and convert it to binary data
                using Stream stream = image.OpenReadStream();
                ImageAnalysisResult result = _ocrClient.Analyze(BinaryData.FromStream(stream), VisualFeatures.Read, new ImageAnalysisOptions { GenderNeutralCaption = true });

                return await Task.FromResult(result);
            }
            catch (Exception e)
            {
                _logger.LogError("Failed to perform OCR on the image with the ImageAnalysis client: {e}", e.Message);
                return await Task.FromException<ImageAnalysisResult>(new HttpRequestException($"Failed to perform OCR on the image with the ImageAnalysis client: {e.Message}"));
            }
        }
    }
}

