using Application.Common;
using Application.DTOs.User;

namespace Application.Interfaces
{
    public interface IUserService
    {
        Task<Result<List<UserDto>>> GetAllAsync();
        Task<Result<UserDto>> GetByIdAsync(string id);
        Task<Result<string>> CreateAsync(CreateUserDto dto);
        Task<Result<string>> UpdateAsync(string id, UpdateUserDto dto);
        Task<Result<string>> DeleteAsync(string id);
    }
}