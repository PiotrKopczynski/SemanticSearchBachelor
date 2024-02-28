using Azure.AI.Vision.ImageAnalysis;
using Azure;
using Azure.Identity;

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
                    _logger.LogError("[ImageAnalysisService] Failed to create the ImageAnalysis client: {e}", e.Message);
                    throw;
                };
            }
            else
            {
                _logger.LogError("[ImageAnalysisService] Could not find the configuration 'ImageAnalysis:Url' or 'ImageAnalysis:APIKey'");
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
            catch (AuthenticationFailedException e)
            {
                _logger.LogError("[ImageAnalysisService] The authentication to perform OCR with Azure AI Image Analysis failed: {e}", e.Message);
                throw;
            }
            catch (HttpRequestException e)
            {
                _logger.LogError("[ImageAnalysisService] Failed to request OCR from Azure AI Image Analysis: {e}", e.Message);
                throw;
            }
            catch (NotSupportedException e)
            {
                _logger.LogError("[ImageAnalysisService] The image file provided to performOCR() is not supported by 'OpenReadStream': {e}", e.Message);
                throw;
            }
            catch (FileNotFoundException e)
            {
                _logger.LogError("[ImageAnalysisService] Failed to find the image file to perform OCR on: {e}", e.Message);
                throw;
            }
            catch (IOException e)
            {
                _logger.LogError("[ImageAnalysisService] Something went wrong when trying to read the image file to perform OCR on: {e}", e.Message);
                throw;
            }
            catch (Exception e) {
                _logger.LogError("[ImageAnalysisService] Unknown failure when trying to perform OCR: {e}", e.Message);
                throw;
            }
        }
    }
}

