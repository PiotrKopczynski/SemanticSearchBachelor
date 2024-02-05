namespace SemanticSearch.Server.Services
{
    public interface IKeyVaultService
    {
        Task<String> GetSecret(string key);
    }
}
