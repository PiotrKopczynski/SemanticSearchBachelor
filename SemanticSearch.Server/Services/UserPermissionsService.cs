
using Gremlin.Net.Driver;
using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.ExceptionHandling;
using System.Security.Claims;

namespace SemanticSearch.Server.Services
{
    public class UserPermissionsService : IUserPermissionsService
    {
        private readonly IExceptionHandler _exceptionHandler;

        public UserPermissionsService(IExceptionHandler exceptionHandler)
        {
            _exceptionHandler = exceptionHandler;
        }

        public async Task<IActionResult> CheckOwnership(string? ownerId, string controllerAndMethodName, ClaimsPrincipal user, IMetadataRepository metadataRepository)
        {
            bool isOwner = false;

            if (ownerId != null)
            {
                // Only the admin or the owner of the document can update the file.
                var userIdClaim = user.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier");
                if (userIdClaim != null && !string.IsNullOrEmpty(userIdClaim.Value))
                {
                    if (ownerId == userIdClaim.Value) // Currently, only admins have the permission to edit ownerless entities.
                    {
                        isOwner = true;
                    }
                }
                else
                {
                    return new ObjectResult("Failed to retrieve user information.")
                    {
                        StatusCode = StatusCodes.Status500InternalServerError
                    };
                }
            }

            string logMessage;
            if (!isOwner)
            {
                logMessage = $"The {controllerAndMethodName} " + "retrieval of user permissions failed for the user with claims: {claims}.";

                // Retrieve the permissions of the user
                var userPermittedBusinessResult = await _exceptionHandler.ExecuteWithExceptionHandling(async () =>
                {
                    var userGroupClaim = user.FindFirst("groups");
                    if (userGroupClaim != null)
                    {
                        string userGroup = userGroupClaim.Value;
                        var businessId = await metadataRepository.GetUserGroupPermissions(userGroup);
                        if (businessId != null && businessId.Count > 0)
                        {
                            return new OkObjectResult(businessId)
                            {
                                StatusCode = StatusCodes.Status200OK
                            };
                        }
                    }
                    return new ObjectResult("Could not retrieve the permissions of the user. Contact an administrator for help.")
                    {
                        StatusCode = StatusCodes.Status400BadRequest
                    };
                }, logMessage, user.Claims);

                // If the result is not a OkObjectResult, something went wrong.
                if (userPermittedBusinessResult is not OkObjectResult userPermittedBusinessOkObjectResult)
                {
                    return userPermittedBusinessResult;
                }
                // Retrieve the businessId from the okObjectResult
                ResultSet<dynamic>? businessIdResultSet = userPermittedBusinessOkObjectResult.Value as ResultSet<dynamic>;

                string? businessId = businessIdResultSet?.FirstOrDefault();

                if (businessId == null)
                {
                    return new ObjectResult("Failed to retrieve user permissions.")
                    {
                        StatusCode = StatusCodes.Status500InternalServerError
                    };
                }
                else if (businessId != "all")
                {
                    return new ObjectResult("You do not have permissions to make changes to this document.")
                    {
                        StatusCode = StatusCodes.Status400BadRequest
                    };
                }
            }

            return new OkResult(){};
        }
    }
}
