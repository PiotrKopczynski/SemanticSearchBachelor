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

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _imageAnalysisService.InitImageAnalysisService();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

}
