using EduExamPortal.Application.Auth;
using EduExamPortal.Domain.Users;
using EduExamPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduExamPortal.Infrastructure.Authentication;

public sealed class AuthService(
    AppDbContext dbContext,
    IPasswordHashService passwordHashService,
    IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await dbContext.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null || !passwordHashService.VerifyPassword(password, user.PasswordHash))
        {
            throw new InvalidLoginException("E-posta veya sifre hatali.");
        }

        if (!user.IsActive)
        {
            throw new InvalidLoginException("Kullanici hesabi pasif durumda.");
        }

        return new AuthResult(jwtTokenService.CreateToken(user), ToDto(user));
    }

    public async Task<AuthUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId && x.IsActive, cancellationToken);

        return user is null ? null : ToDto(user);
    }

    private static AuthUserDto ToDto(AppUser user)
    {
        return new AuthUserDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            RoleDisplayNames.GetDisplayName(user.Role));
    }
}
