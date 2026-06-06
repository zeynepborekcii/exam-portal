using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EduExamPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AppUsers",
                columns: new[] { "Id", "CreatedAt", "Email", "FullName", "IsActive", "PasswordHash", "Role" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111111"), new DateTime(2026, 6, 3, 0, 0, 0, 0, DateTimeKind.Utc), "manager@eduexam.local", "Manager", true, "v1.100000.LQ2O0iwmloUWHBtGE8Enmg==.TdIXyCgGzolmY/zU7RHdj5GPLN9EyUNAsWLt/cNYPmY=", "Manager" },
                    { new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2026, 6, 3, 0, 0, 0, 0, DateTimeKind.Utc), "teacher@eduexam.local", "Teacher", true, "v1.100000./NnqP5IIzUMMXNjtkKkTWg==.8h0joQ2pyZ+l9TqHkl7Eo3ZEpGMXJdpBk6x8omMxfWA=", "Teacher" },
                    { new Guid("33333333-3333-3333-3333-333333333333"), new DateTime(2026, 6, 3, 0, 0, 0, 0, DateTimeKind.Utc), "student@eduexam.local", "Student", true, "v1.100000.RGm1PY0bhw1hhVR60LYG/w==.ivfzdvQzAbXbNZcym0LmVHQKp4tMq0stueceTjo4u+Q=", "Student" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Email",
                table: "AppUsers",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppUsers");
        }
    }
}
