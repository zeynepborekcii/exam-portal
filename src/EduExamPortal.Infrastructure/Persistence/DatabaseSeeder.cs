using EduExamPortal.Application.Auth;
using EduExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduExamPortal.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        await dbContext.Database.MigrateAsync();

        await EnsureUserAsync(
            dbContext,
            passwordHashService,
            "Manager",
            "manager@eduexam.local",
            "Manager123*",
            UserRole.Manager);

        await EnsureUserAsync(
            dbContext,
            passwordHashService,
            "Teacher",
            "teacher@eduexam.local",
            "Teacher123*",
            UserRole.Teacher);

        await EnsureUserAsync(
            dbContext,
            passwordHashService,
            "Student",
            "student@eduexam.local",
            "Student123*",
            UserRole.Student);
    }

    private static async Task EnsureUserAsync(
        AppDbContext dbContext,
        IPasswordHashService passwordHashService,
        string fullName,
        string email,
        string password,
        UserRole role)
    {
        var exists = await dbContext.AppUsers.AnyAsync(x => x.Email == email);
        if (exists)
        {
            return;
        }

        dbContext.AppUsers.Add(new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            PasswordHash = passwordHashService.HashPassword(password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync();
    }
}
