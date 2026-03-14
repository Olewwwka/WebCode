using WebCode.Application.Enums;

namespace WebCode.Application.DTO
{
    public record RunRequest
    {
        public Languages Language { get; set; }
        public string Code { get; set; } = string.Empty;
    }
}
