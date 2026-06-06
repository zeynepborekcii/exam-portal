namespace EduExamPortal.Application.Auth;

public sealed record AuthUserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string RoleDisplayName);
