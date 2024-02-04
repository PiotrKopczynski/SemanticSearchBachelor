using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using System;

namespace SemanticSearch.Server.Services
{
    public class KeyVaultService : IKeyVaultService
    {
        private readonly SecretClient? _secretClient;
        private readonly ILogger<KeyVaultService> _logger;

        public KeyVaultService(ILogger<KeyVaultService> logger, IConfiguration configuration) {
            _logger = logger;
            var uri = configuration["KeyVault:Url"];

            if (uri != null)
            {
                _logger.LogInformation("Successfully found the configuration 'KeyVault:Url'");
                try
                {
                    // Try to create the client towards the key vault API
                    _secretClient = new SecretClient(new Uri(uri), new DefaultAzureCredential());
                    _logger.LogInformation("Successfully created the secret client");
                }
                catch (Exception e)
                {
                    throw new InvalidOperationException($"Failed to create the secret client: {e}", e);
                };
            }
            else
            {
                throw new InvalidOperationException("Could not find the configuration 'KeyVault:Url'");
            }
        }

        public async Task<String> GetSecret(string key)
        {
            try
            {
                // Try to retrieve a secret from the key vault
                KeyVaultSecret result = await _secretClient.GetSecretAsync(key);
                _logger.LogInformation("Successfully retrieved a secret from the key vault");
                return result.Value.ToString();
            }
            catch (Exception e)
            {
                _logger.LogError($"Failed to retrieve {key} from the key vault", key);
                return await Task.FromException<String>(new HttpRequestException($"Failed to retrieve a secret form the key vault: {e}", e));
            }
        }
    }
}
