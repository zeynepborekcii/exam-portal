using EduExamPortal.Domain.Users;

namespace EduExamPortal.Application.Auth;

public static class RoleDisplayNames
{
    public static string GetDisplayName(UserRole role)
    {
        return role switch
        {
            UserRole.Manager => "M\u00fcd\u00fcr",
            UserRole.Teacher => "\u00d6\u011fretmen",
            UserRole.Student => "\u00d6\u011frenci",
            _ => role.ToString()
        };
    }
}
