using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace SemanticSearch.Server.Services
{
    public class KeyVaultService : IKeyVaultService
    {
        private readonly SecretClient _secretClient;
        private readonly ILogger<KeyVaultService> _logger;
        public KeyVaultService(ILogger<KeyVaultService> logger, IConfiguration configuration) {
            _logger = logger;
            var uri = configuration["KeyVault:Url"];
            if (uri == null) { 
                throw new ArgumentNullException(nameof(uri));
            }
            else
            {
                _secretClient = new SecretClient(new Uri(uri), new DefaultAzureCredential());
            }
        }

        public async Task<String> GetSecret(string key)
        {
            KeyVaultSecret result = await _secretClient.GetSecretAsync(key);
            return result.Value.ToString();
        }
    }
}
