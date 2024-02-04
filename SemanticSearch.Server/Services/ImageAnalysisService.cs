using Azure.AI.Vision.ImageAnalysis;
using Azure.Identity;
using Azure;
using System.Net.Sockets;

namespace SemanticSearch.Server.Services
{
    public class ImageAnalysisService : IImageAnalysisService
    {
        private readonly IKeyVaultService _keyVaultService;
        private readonly ILogger<ImageAnalysisService> _logger;
        private string? _apiKey;
        private string? _apiEndpoint;
        private ImageAnalysisClient? _ocrClient;

        public ImageAnalysisService(ILogger<ImageAnalysisService> logger, IConfiguration configuration, IKeyVaultService keyVaultService)
        {
            _keyVaultService = keyVaultService;
            _logger = logger;
            _apiKey = null;
            _ocrClient = null; 
            var url = configuration["ImageAnalysis:Url"];
            if (url != null) {
                _apiEndpoint = url; 
                    }
            else
            {
                _apiEndpoint = null; 
            }
        }

        public async Task InitImageAnalysisService()
        {
            try
            {
                _apiKey = await _keyVaultService.GetSecret("OCR-API-Key");
                _ocrClient = new ImageAnalysisClient(new Uri(_apiEndpoint), new AzureKeyCredential(_apiKey));
            }
            catch (AuthenticationFailedException e)
            {
            };
        }

        public async Task<ImageAnalysisResult> PerformOCR()
        {
            using FileStream stream = new FileStream("test.png", FileMode.Open);
            BinaryData image = BinaryData.FromStream(stream);

            if (_ocrClient != null)
            {
                ImageAnalysisResult result = _ocrClient.Analyze(
                image,
                VisualFeatures.Read,
                new ImageAnalysisOptions { GenderNeutralCaption = true });
                return await Task.FromResult(result);
            }
            else throw new AccessViolationException();
        }
    }
}
