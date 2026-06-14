using Application.Common;
using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Domain.Entities.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Application.Services
{
    public class AuthService(UserManager<User> userManager,
        ITokenService tokenService,
        IEmailService emailService,
        ILogger<AuthService> logger) : IAuthService
    {
        public async Task<Result<string>> RegisterAsync(RegisterDto dto)
        {
            logger.LogInformation("Попытка регистрации пользователя с email {Email}", dto.Email);

            var existingUser = await userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                logger.LogWarning("Регистрация не удалась: email {Email} уже занят", dto.Email);
                return Result<string>.Failure("Пользователь с таким email уже существует", ErrorType.Conflict);
            }

            var newUser = new User
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName
            };

            var result = await userManager.CreateAsync(newUser, dto.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogWarning("Регистрация не удалась для email {Email}: {Errors}", dto.Email, errors);
                return Result<string>.Failure(errors, ErrorType.ValidationError);
            }

            await userManager.AddToRoleAsync(newUser, UserRoles.User);

            logger.LogInformation("Пользователь {Email} успешно зарегистрирован", dto.Email);

            return Result<string>.Success("Regiter added successfully");
        }

        public async Task<Result<string>> LoginAsync(LoginDto dto)
        {
            logger.LogInformation("Попытка входа для email {Email}", dto.Email);

            var user = await userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                logger.LogWarning("Вход не удался: пользователь с email {Email} не найден", dto.Email);
                return Result<string>.Failure("Неверный email или пароль", ErrorType.Unauthorized);
            }

            var passwordValid = await userManager.CheckPasswordAsync(user, dto.Password);

            if (!passwordValid)
            {
                logger.LogWarning("Вход не удался для {Email}: неверный пароль", dto.Email);
                return Result<string>.Failure("Неверный email или пароль", ErrorType.Unauthorized);
            }

            var token = await tokenService.GenerateTokenAsync(user);

            logger.LogInformation("Пользователь {Email} успешно вошёл в систему", dto.Email);

            return Result<string>.Success(token);
        }

        public async Task<Result<string>> ChangePasswordAsync(string userId, ChangePasswordDto dto)
        {
            logger.LogInformation("Попытка смены пароля для пользователя {UserId}", userId);

            if (dto.NewPassword != dto.ConfirmPassword)
            {
                logger.LogWarning("Смена пароля не удалась для {UserId}: пароли не совпадают", userId);
                return Result<string>.Failure("Пароли не совпадают", ErrorType.ValidationError);
            }

            if (dto.OldPassword == dto.NewPassword)
            {
                logger.LogWarning("Смена пароля не удалась для {UserId}: новый пароль совпадает со старым", userId);
                return Result<string>.Failure("Новый пароль должен отличаться от старого", ErrorType.ValidationError);
            }

            var user = await userManager.FindByIdAsync(userId);

            if (user == null)
            {
                logger.LogWarning("Смена пароля не удалась: пользователь {UserId} не найден", userId);
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            var result = await userManager.ChangePasswordAsync(user, dto.OldPassword, dto.NewPassword);

            if (result.Succeeded)
            {
                logger.LogInformation("Пароль успешно изменён для пользователя {UserId}", userId);
                return Result<string>.Success("Пароль успешно изменён");
            }

            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            logger.LogWarning("Смена пароля не удалась для {UserId}: {Errors}", userId, errors);
            return Result<string>.Failure(errors, ErrorType.ValidationError);
        }

        public async Task<Result<string>> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            logger.LogInformation("Запрос восстановления пароля для email {Email}", dto.Email);

            var user = await userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                logger.LogWarning("Восстановление пароля не удалось: пользователь с email {Email} не найден", dto.Email);
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            var code = Random.Shared.Next(100000, 999999).ToString();

            user.ResetCode = code;
            user.ResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(10);

            await userManager.UpdateAsync(user);

            var subject = "Код восстановления пароля";
            var body = $"Ваш код для восстановления пароля: {code}";

            await emailService.SendEmailAsync(user.Email, subject, body);

            logger.LogInformation("Код восстановления пароля отправлен на email {Email}", dto.Email);

            return Result<string>.Success("Код отправлен на email");
        }

        public async Task<Result<string>> VerifyCodeAsync(VerifyCodeDto dto)
        {
            logger.LogInformation("Проверка кода восстановления для email {Email}", dto.Email);

            var user = await userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                logger.LogWarning("Проверка кода не удалась: пользователь с email {Email} не найден", dto.Email);
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            if (user.ResetCode != dto.Code || user.ResetCodeExpiresAt < DateTime.UtcNow)
            {
                logger.LogWarning("Неверный или истёкший код восстановления для email {Email}", dto.Email);
                return Result<string>.Failure("Неверный или истёкший код", ErrorType.BadRequest);
            }

            logger.LogInformation("Код подтверждён для email {Email}", dto.Email);

            return Result<string>.Success("Код подтверждён");
        }

        public async Task<Result<string>> ResetPasswordAsync(ResetPasswordDto dto)
        {
            logger.LogInformation("Попытка сброса пароля для email {Email}", dto.Email);

            if (dto.NewPassword != dto.ConfirmPassword)
            {
                logger.LogWarning("Сброс пароля не удался для {Email}: пароли не совпадают", dto.Email);
                return Result<string>.Failure("Пароли не совпадают", ErrorType.ValidationError);
            }

            var user = await userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                logger.LogWarning("Сброс пароля не удался: пользователь с email {Email} не найден", dto.Email);
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            if (user.ResetCode != dto.Code || user.ResetCodeExpiresAt < DateTime.UtcNow)
            {
                logger.LogWarning("Сброс пароля не удался для {Email}: неверный или истёкший код", dto.Email);
                return Result<string>.Failure("Неверный или истёкший код", ErrorType.BadRequest);
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var result = await userManager.ResetPasswordAsync(user, token, dto.NewPassword);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogWarning("Сброс пароля не удался для {Email}: {Errors}", dto.Email, errors);
                return Result<string>.Failure(errors, ErrorType.ValidationError);
            }

            user.ResetCode = null;
            user.ResetCodeExpiresAt = null;
            await userManager.UpdateAsync(user);

            logger.LogInformation("Пароль успешно сброшен для email {Email}", dto.Email);

            return Result<string>.Success("Пароль успешно изменён");
        }
    }
}