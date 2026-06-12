using DuAnWeb.Data;
using DuAnWeb.Models.Dtos;
using DuAnWeb.Models.Entities;
using DuAnWeb.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Services;

public class AuthService(ApplicationDbContext db, IPasswordHasher<User> passwordHasher) : IAuthService
{
    private static readonly HashSet<string> AllowedAreas = new(StringComparer.OrdinalIgnoreCase)
    {
        "ADMIN", "CASHIER", "KITCHEN"
    };

    public async Task<AuthUserDto?> ValidateCredentialsAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var requestedArea = request.Area.Trim().ToUpperInvariant();
        if (!AllowedAreas.Contains(requestedArea))
        {
            return null;
        }

        var username = request.Username.Trim();
        var user = await db.Users
            .AsNoTracking()
            .Include(x => x.Role)
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Username == username && x.IsActive);

        if (user == null)
        {
            return null;
        }

        var passwordResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var permissions = user.UserRoles
            .Select(x => x.Role.RoleCode)
            .Append(user.Role.RoleCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.ToUpperInvariant())
            .Distinct()
            .ToArray();

        if (!permissions.Contains(requestedArea, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        return new AuthUserDto
        {
            UserId = user.UserId,
            Username = user.Username,
            FullName = user.FullName,
            ActiveArea = requestedArea,
            Permissions = permissions
        };
    }
}
