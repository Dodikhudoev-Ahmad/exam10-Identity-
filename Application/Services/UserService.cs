using Application.Common;
using Application.DTOs.User;
using Application.DTOs.User;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Application.Services
{
    public class UserService(UserManager<User> userManager, RoleManager<IdentityRole> roleManager) : IUserService
    {
        public async Task<Result<List<UserDto>>> GetAllAsync()
        {
            var users = userManager.Users.ToList();
            var userDtos = new List<UserDto>();

            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);

                userDtos.Add(new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? string.Empty
                });
            }

            return Result<List<UserDto>>.Success(userDtos);
        }

        public async Task<Result<UserDto>> GetByIdAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Result<UserDto>.Failure("Id не может быть пустым", ErrorType.ValidationError);
            }

            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return Result<UserDto>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            var roles = await userManager.GetRolesAsync(user);

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName ?? string.Empty,
                Role = roles.FirstOrDefault() ?? string.Empty
            };

            return Result<UserDto>.Success(userDto);
        }

        public async Task<Result<string>> CreateAsync(CreateUserDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                return Result<string>.Failure("Email не может быть пустым", ErrorType.ValidationError);
            }

            if (string.IsNullOrWhiteSpace(dto.Password))
            {
                return Result<string>.Failure("Пароль не может быть пустым", ErrorType.ValidationError);
            }

            if (string.IsNullOrWhiteSpace(dto.FullName))
            {
                return Result<string>.Failure("Имя не может быть пустым", ErrorType.ValidationError);
            }

            if (string.IsNullOrWhiteSpace(dto.Role))
            {
                return Result<string>.Failure("Роль не может быть пустой", ErrorType.ValidationError);
            }

            var existingUser = await userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                return Result<string>.Failure("Пользователь с таким email уже существует", ErrorType.Conflict);
            }

            var roleExists = await roleManager.RoleExistsAsync(dto.Role);

            if (!roleExists)
            {
                return Result<string>.Failure("Указанная роль не существует", ErrorType.BadRequest);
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
                return Result<string>.Failure(errors, ErrorType.ValidationError);
            }

            await userManager.AddToRoleAsync(newUser, dto.Role);

            return Result<string>.Success("Пользователь создан");
        }

        public async Task<Result<string>> UpdateAsync(string id, UpdateUserDto dto)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Result<string>.Failure("Id не может быть пустым", ErrorType.ValidationError);
            }

            if (string.IsNullOrWhiteSpace(dto.FullName))
            {
                return Result<string>.Failure("Имя не может быть пустым", ErrorType.ValidationError);
            }

            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            user.FullName = dto.FullName;
            await userManager.UpdateAsync(user);

            if (!string.IsNullOrWhiteSpace(dto.Role))
            {
                var roleExists = await roleManager.RoleExistsAsync(dto.Role);

                if (!roleExists)
                {
                    return Result<string>.Failure("Указанная роль не существует", ErrorType.BadRequest);
                }

                var currentRoles = await userManager.GetRolesAsync(user);
                await userManager.RemoveFromRolesAsync(user, currentRoles);
                await userManager.AddToRoleAsync(user, dto.Role);
            }

            return Result<string>.Success("Пользователь обновлён");
        }

        public async Task<Result<string>> DeleteAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Result<string>.Failure("Id не может быть пустым", ErrorType.ValidationError);
            }

            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return Result<string>.Failure("Пользователь не найден", ErrorType.NotFound);
            }

            await userManager.DeleteAsync(user);

            return Result<string>.Success("Пользователь удалён");
        }
    }
}