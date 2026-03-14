using IdentityService.Core.Enums;

namespace IdentityService.Application.DTO
{
    public class UsersSideBarBarModel
    {
        public Guid Id {  get; set; }
        public string Name { get; set; } = string.Empty;
        public string? PhotoPath { get; set; }
        public bool IsOnline { get; set; }
        public DateTime LastOnline { get; set; }
        public FriendStatus FriendStatus { get; set; }
    }
}
