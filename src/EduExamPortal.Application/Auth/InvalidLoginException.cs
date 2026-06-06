namespace EduExamPortal.Application.Auth;

public sealed class InvalidLoginException(string message) : Exception(message);
