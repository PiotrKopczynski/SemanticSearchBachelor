using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using System.Security.Claims;

namespace SemanticSearch.Server.Services
{
    public interface IUserPermissionsService
    {
        /// <summary>
        /// Function for checking whether a ownerId matches the userId of the user that calls the endpoint.
        /// </summary>
        /// <returns>
        /// A bool representing whether ownerId and userId from the authorization token match.
        /// </returns>
        Task<IActionResult> CheckOwnership(string? ownerId, string controllerAndMethodName, ClaimsPrincipal user, IMetadataRepository metadataRepository);
    }
}
