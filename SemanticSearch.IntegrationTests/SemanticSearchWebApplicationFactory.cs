using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SemanticSearch.IntegrationTests
{
    internal class SemanticSearchWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Change configuration values so that integrations tests uses test resources
            Dictionary<string, string?> configValues = new() 
            {
                { "AzureBlobStorage:ContainerName", "documentstest"},
                { "GremlinConfiguration:GraphName", "DocumentMetadataGraphTest" },
                { "ELKConfiguration:searchTableIndex", "search-searchtabletest" },
                { "AzureServiceBus:Queue", "semanticservertest" },
                { "AzureServiceBus:Topic", "bundle-2" },
                { "AzureTableStorage:TableName", "SemanticServerTest" }
            };
            var config = new ConfigurationBuilder().AddInMemoryCollection(configValues).Build();

            // Need to override the configuration used during the creation of the application
            builder.UseConfiguration(config).ConfigureAppConfiguration(configBuilder =>
            {
                // Also need to override the configuration that was added when doing WebApplication.CreateBuilder(args) in Program.cs
                configBuilder.AddInMemoryCollection(configValues);
            });

            // Add authentication that will be used for integration tests
            builder.ConfigureTestServices(services => 
            services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", options => { }));
        }
    }
}
