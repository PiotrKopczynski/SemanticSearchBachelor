using Azure;
using Azure.AI.Vision.ImageAnalysis;
using Azure.Identity;
using SemanticSearch.Server.Controllers;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class OCRRepository : IOCRRepository
    {
        private readonly KeyVaultService _keyVaultService;
        private readonly ILogger<ImageController> _logger;

        public OCRRepository(ILogger<ImageController> logger, KeyVaultService keyVaultService)
        {
            _logger = logger;
            _keyVaultService = keyVaultService;
        }
        public async Task<ImageAnalysisResult> PerformOCR()
        {
            String? ocrKey = null;
            String? ocrEndpoint = null;

            try
            {
                ocrKey = await _keyVaultService.GetSecret("OCR-API-Key");
            }
            catch (AuthenticationFailedException e)
            {
            };
            try
            {
                ocrEndpoint = await _keyVaultService.GetSecret("OCR-API-Endpoint");
            }
            catch (AuthenticationFailedException e)
            {
            };

            if (ocrEndpoint != null && ocrKey != null)
            {
                var ocrClient = new ImageAnalysisClient(new Uri(ocrEndpoint), new AzureKeyCredential(ocrKey));
                using FileStream stream = new FileStream("test.png", FileMode.Open);
                BinaryData image = BinaryData.FromStream(stream);

                ImageAnalysisResult result = ocrClient.Analyze(
                image,
                VisualFeatures.Read,
                new ImageAnalysisOptions { GenderNeutralCaption = true });


                return await Task.FromResult(result);
            }
            else
            {
                throw new InvalidOperationException("Could not create ImageAnalysis client because OCR API key and OCR endpoint was not retrieved.");
            }
        }
    }
}
