using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace SemanticSearch.Server.Services
{
    public class KeyVaultService : IKeyVaultService
    {
        private readonly SecretClient _secretClient;
        public KeyVaultService() {
            _secretClient = new SecretClient(new Uri("https://KVBachelorGR7.vault.azure.net/"), new DefaultAzureCredential());
        }

        public async Task<String> GetSecret(string key)
        {
            KeyVaultSecret result = await _secretClient.GetSecretAsync(key);
            return result.Value.ToString();
        }
    }
}
