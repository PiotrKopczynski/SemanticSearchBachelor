using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.DTO
{
    public class AddUserGroupDTO
    {
        public required string GroupId { get; set; }
        public required string GroupName { get; set; }
        public required List<string> BusinessIds { get; set;}

    }
}
