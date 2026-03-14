using System.ComponentModel.DataAnnotations;

namespace ProjectService.Application.Contracts.Requests;

public class SendNotificationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;
}


