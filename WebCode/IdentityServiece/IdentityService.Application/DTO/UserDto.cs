using IdentityService.Core.Entities;

namespace IdentityService.Application.DTO
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public RoleEntity Role { get; set; }

        public string Name { get; set; }
        public string Email { get; set; }
        public string PhotoPath { get; set; } = string.Empty;
        public string? TelegramId { get; set; }

        public bool IsOnline { get; set; }
        public DateTime LastOnline { get; set; }

    }
}
