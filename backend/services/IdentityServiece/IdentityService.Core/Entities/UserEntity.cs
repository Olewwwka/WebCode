namespace IdentityService.Core.Entities
{
    public class UserEntity
    {
        public Guid Id { get; set; }

        public Guid RoleId { get; set; }
        public RoleEntity Role { get; set; }

        public string Name { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string PhotoPath { get; set; }  = string.Empty;
        public string? TelegramId { get; set; }

        public bool IsOnline { get; set; }
        public DateTime LastOnline {  get; set; }
        public bool IsBanned { get; set; } = false;
        public string? BanReason { get; set; }

        public List<UserFriend > Friends { get; set; } = new List<UserFriend>();
        public List<UserFriend> FriendOf { get; set; } = new List<UserFriend>();
        public UserEntity()
        {
            
        }
    }
}
