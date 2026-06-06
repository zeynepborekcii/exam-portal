namespace EduExamPortal.Application.Auth;

public sealed record AuthResult(string Token, AuthUserDto User);
