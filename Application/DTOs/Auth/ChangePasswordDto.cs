using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Auth
{
    public class ChangePasswordDto
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        [Compare("NewPassword", ErrorMessage = "Passwords is inconsistent")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}