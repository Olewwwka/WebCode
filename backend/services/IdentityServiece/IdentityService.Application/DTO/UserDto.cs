namespace IdentityService.Application.DTO
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhotoPath { get; set; } = string.Empty;
        public string? TelegramId { get; set; }
        public bool IsOnline { get; set; }
        public DateTime LastOnline { get; set; }
    }
}
