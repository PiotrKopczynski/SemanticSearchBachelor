using Microsoft.AspNetCore.Identity.Data;

namespace SemanticSearch.Server.Models
{
    public class CustomRegisterRequest
    {
        // The user's email address which acts as a user name.
        public required string Email { get; init; }
        // The user's password.
        public required string Password { get; init; }
        // The user's first name.
        public required string FirstName { get; init; }
        // The user's last name.
        public required string LastName { get; init; }
    }
}
