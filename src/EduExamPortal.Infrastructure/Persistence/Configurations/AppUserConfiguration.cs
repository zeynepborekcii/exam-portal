using EduExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduExamPortal.Infrastructure.Persistence.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AppUsers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FullName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Email)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => x.Email)
            .IsUnique();

        builder.Property(x => x.PasswordHash)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasData(
            new AppUser
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                FullName = "Manager",
                Email = "manager@eduexam.local",
                PasswordHash = "v1.100000.LQ2O0iwmloUWHBtGE8Enmg==.TdIXyCgGzolmY/zU7RHdj5GPLN9EyUNAsWLt/cNYPmY=",
                Role = UserRole.Manager,
                IsActive = true,
                CreatedAt = new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc)
            },
            new AppUser
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                FullName = "Teacher",
                Email = "teacher@eduexam.local",
                PasswordHash = "v1.100000./NnqP5IIzUMMXNjtkKkTWg==.8h0joQ2pyZ+l9TqHkl7Eo3ZEpGMXJdpBk6x8omMxfWA=",
                Role = UserRole.Teacher,
                IsActive = true,
                CreatedAt = new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc)
            },
            new AppUser
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                FullName = "Student",
                Email = "student@eduexam.local",
                PasswordHash = "v1.100000.RGm1PY0bhw1hhVR60LYG/w==.ivfzdvQzAbXbNZcym0LmVHQKp4tMq0stueceTjo4u+Q=",
                Role = UserRole.Student,
                IsActive = true,
                CreatedAt = new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc)
            });
    }
}
