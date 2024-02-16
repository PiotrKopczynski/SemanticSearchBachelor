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
                    throw new InvalidOperationException($"Failed to create the ImageAnalysis client: {e}", e);
                };
            }
            else
            {
                throw new InvalidOperationException("Could not find the configuration 'ImageAnalysis:Url' or 'ImageAnalysis:APIKey'");
            }
        }

        public async Task<ImageAnalysisResult> PerformOCR()
        {
            BinaryData? image;

            try
            {
                // Create a filestream to read an image to binary data from a local file
                _logger.LogInformation("Reading local image");
                using FileStream stream = new FileStream("test.png", FileMode.Open);
                image = BinaryData.FromStream(stream);
            }
            catch (Exception e)
            {
                _logger.LogError("Image file to perform OCR on was not found");
                return await Task.FromException<ImageAnalysisResult>(new FileNotFoundException($"The image file could not be found: {e}", e));
            }

            try
            {
                // Analyzing the image with the ImageAnalysis client
                ImageAnalysisResult result = _ocrClient.Analyze(
                image,
                VisualFeatures.Read,
                new ImageAnalysisOptions { GenderNeutralCaption = true });

                _logger.LogInformation("Successfully completed OCR on the image");
                return await Task.FromResult(result);
            }
            catch (Exception e)
            {
                _logger.LogError("Failed to perform OCR with the ImageAnalysis client");
                return await Task.FromException<ImageAnalysisResult>(new HttpRequestException($"Failed to perform OCR with the ImageAnalysis client: {e}", e));
            }
        }
    }
}

