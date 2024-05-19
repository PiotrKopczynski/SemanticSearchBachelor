using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SemanticSearch.IntegrationTests
{
    internal class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IConfiguration _configuration;
        public TestAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options, 
            ILoggerFactory logger, 
            UrlEncoder encoder,
            IConfiguration configuration) : base(options, logger, encoder)
        {
            _configuration = configuration;
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var adminGroupId = _configuration["AzureADGroupId:AdminGroup"] ?? throw new Exception("Could not get the admin group id");

            var claims = new[]
            {
                new Claim("preferred_username", "testUser"),
                new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname", "test"),
                new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname", "testesen"),
                new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", "1234"),
                new Claim("groups", adminGroupId)
            };
            var id  = new ClaimsIdentity(claims, "Test");
            var principal = new ClaimsPrincipal(id);
            var ticket = new AuthenticationTicket(principal, "Test");

            var result = AuthenticateResult.Success(ticket);

            return Task.FromResult(result); 
        }
    }
}
