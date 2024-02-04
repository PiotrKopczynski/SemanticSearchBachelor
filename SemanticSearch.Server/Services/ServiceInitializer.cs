namespace SemanticSearch.Server.Services
{
    public class ServiceInitializer : IHostedService
    {
        private readonly IImageAnalysisService _imageAnalysisService;
        private readonly ILogger<ServiceInitializer> _logger;

        public ServiceInitializer(ILogger<ServiceInitializer> logger, IImageAnalysisService imageAnalysisService)
        {
            _logger = logger;
            _imageAnalysisService = imageAnalysisService;
        }

        // Operations to be executed during the startup of the application 
        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Trying to initalize the ImageAnalysis service");
            _imageAnalysisService.InitImageAnalysisService();
            return Task.CompletedTask;
        }

        // Operations to be executed when exiting the application 
        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

}
