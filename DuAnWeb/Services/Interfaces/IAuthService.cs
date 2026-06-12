using DuAnWeb.Models.Dtos;

namespace DuAnWeb.Services.Interfaces;

public interface IAuthService
{
    Task<AuthUserDto?> ValidateCredentialsAsync(LoginRequest request);
}
