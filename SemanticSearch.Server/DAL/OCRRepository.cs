using Azure.AI.Vision.ImageAnalysis;
using Azure;
using SemanticSearch.Server.Controllers;

namespace SemanticSearch.Server.DAL
{
    public class OCRRepository : IOCRRepository
    {
        private readonly ILogger<ImageController> _logger;

        public OCRRepository(ILogger<ImageController> logger)
        {
            _logger = logger;
        }
        public Task<ImageAnalysisResult> PerformOCR()
        {
            string endpoint = Environment.GetEnvironmentVariable("VISION_ENDPOINT");
            string key = Environment.GetEnvironmentVariable("VISION_KEY");

            ImageAnalysisClient client = new ImageAnalysisClient(new Uri(endpoint), new AzureKeyCredential(key));

            using FileStream stream = new FileStream("test.png", FileMode.Open);
            BinaryData image = BinaryData.FromStream(stream);

            ImageAnalysisResult result = client.Analyze(
            image,
            VisualFeatures.Read,
            new ImageAnalysisOptions { GenderNeutralCaption = true });


            return Task.FromResult(result);
        }
    }
}
