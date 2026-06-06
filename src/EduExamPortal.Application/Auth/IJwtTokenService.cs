using EduExamPortal.Domain.Users;

namespace EduExamPortal.Application.Auth;

public interface IJwtTokenService
{
    string CreateToken(AppUser user);
}
