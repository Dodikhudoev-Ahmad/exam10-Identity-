using Application.Common;
using Application.DTOs.Auth;

namespace Application.Interfaces
{
    public interface IAuthService
    {
        Task<Result<string>> RegisterAsync(RegisterDto dto);
        Task<Result<string>> LoginAsync(LoginDto dto);
        Task<Result<string>> ChangePasswordAsync(string userId, ChangePasswordDto dto);
        Task<Result<string>> ForgotPasswordAsync(ForgotPasswordDto dto);
        Task<Result<string>> VerifyCodeAsync(VerifyCodeDto dto);
        Task<Result<string>> ResetPasswordAsync(ResetPasswordDto dto);
    }
}