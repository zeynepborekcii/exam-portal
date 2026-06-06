using EduExamPortal.Application.Auth;
using EduExamPortal.Domain.Courses;
using EduExamPortal.Domain.StudentExams;
using EduExamPortal.Domain.Users;
using EduExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduExamPortal.API.Controllers.Manager;

[ApiController]
[Authorize(Policy = "ManagerOnly")]
[Route("api/manager")]
public sealed class ManagerController(
    AppDbContext dbContext,
    IPasswordHashService passwordHashService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<ManagerDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var teacherCount = await dbContext.AppUsers.CountAsync(x => x.Role == UserRole.Teacher, cancellationToken);
        var studentCount = await dbContext.AppUsers.CountAsync(x => x.Role == UserRole.Student, cancellationToken);
        var courseCount = await dbContext.Courses.CountAsync(cancellationToken);

        return Ok(new ManagerDashboardResponse(
            teacherCount,
            studentCount,
            courseCount,
            TotalExamCount: 0));
    }

    [HttpGet("teachers")]
    public async Task<ActionResult<IReadOnlyList<ManagerUserResponse>>> GetTeachers(CancellationToken cancellationToken)
    {
        return Ok(await GetUsersByRoleAsync(UserRole.Teacher, cancellationToken));
    }

    [HttpPost("teachers")]
    public async Task<ActionResult<ManagerUserResponse>> CreateTeacher(
        [FromBody] CreateManagerUserRequest request,
        CancellationToken cancellationToken)
    {
        return await CreateUserAsync(request, UserRole.Teacher, cancellationToken);
    }

    [HttpGet("students")]
    public async Task<ActionResult<IReadOnlyList<ManagerUserResponse>>> GetStudents(CancellationToken cancellationToken)
    {
        return Ok(await GetUsersByRoleAsync(UserRole.Student, cancellationToken));
    }

    [HttpPost("students")]
    public async Task<ActionResult<ManagerUserResponse>> CreateStudent(
        [FromBody] CreateManagerUserRequest request,
        CancellationToken cancellationToken)
    {
        return await CreateUserAsync(request, UserRole.Student, cancellationToken);
    }

    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<ManagerUserResponse>>> GetUsers(CancellationToken cancellationToken)
    {
        var users = await dbContext.AppUsers
            .AsNoTracking()
            .OrderBy(x => x.Role)
            .ThenBy(x => x.FullName)
            .Select(x => ToUserResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetCourses(CancellationToken cancellationToken)
    {
        var courses = await dbContext.Courses
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => ToCourseResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpPost("courses")]
    public async Task<ActionResult<CourseResponse>> CreateCourse(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var code = request.Code.Trim().ToUpperInvariant();
        var description = request.Description.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new ErrorResponse("Ders adi zorunludur."));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new ErrorResponse("Ders kodu zorunludur."));
        }

        var codeExists = await dbContext.Courses.AnyAsync(x => x.Code == code, cancellationToken);
        if (codeExists)
        {
            return BadRequest(new ErrorResponse("Bu ders kodu zaten kullaniliyor."));
        }

        var course = new Course
        {
            Id = Guid.NewGuid(),
            Name = name,
            Code = code,
            Description = description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetCourses), new { id = course.Id }, ToCourseResponse(course));
    }

    [HttpPost("courses/{courseId:guid}/assign-teacher")]
    public async Task<ActionResult<CourseAssignmentUserResponse>> AssignTeacher(
        Guid courseId,
        [FromBody] AssignUserToCourseRequest request,
        CancellationToken cancellationToken)
    {
        var course = await GetActiveCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return BadRequest(new ErrorResponse("Aktif ders bulunamadi."));
        }

        var teacher = await dbContext.AppUsers
            .FirstOrDefaultAsync(x => x.Id == request.UserId && x.Role == UserRole.Teacher, cancellationToken);

        if (teacher is null)
        {
            return BadRequest(new ErrorResponse("Ogretmen bulunamadi."));
        }

        if (!teacher.IsActive)
        {
            return BadRequest(new ErrorResponse("Pasif ogretmen derse atanamaz."));
        }

        var exists = await dbContext.TeacherCourses
            .AnyAsync(x => x.CourseId == courseId && x.TeacherId == request.UserId, cancellationToken);

        if (exists)
        {
            return BadRequest(new ErrorResponse("Bu ogretmen zaten bu derse atanmis."));
        }

        dbContext.TeacherCourses.Add(new TeacherCourse
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            TeacherId = request.UserId,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToAssignmentUserResponse(teacher, DateTime.UtcNow));
    }

    [HttpPost("courses/{courseId:guid}/assign-student")]
    public async Task<ActionResult<CourseAssignmentUserResponse>> AssignStudent(
        Guid courseId,
        [FromBody] AssignUserToCourseRequest request,
        CancellationToken cancellationToken)
    {
        var course = await GetActiveCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return BadRequest(new ErrorResponse("Aktif ders bulunamadi."));
        }

        var student = await dbContext.AppUsers
            .FirstOrDefaultAsync(x => x.Id == request.UserId && x.Role == UserRole.Student, cancellationToken);

        if (student is null)
        {
            return BadRequest(new ErrorResponse("Ogrenci bulunamadi."));
        }

        if (!student.IsActive)
        {
            return BadRequest(new ErrorResponse("Pasif ogrenci derse atanamaz."));
        }

        var exists = await dbContext.StudentCourses
            .AnyAsync(x => x.CourseId == courseId && x.StudentId == request.UserId, cancellationToken);

        if (exists)
        {
            return BadRequest(new ErrorResponse("Bu ogrenci zaten bu derse atanmis."));
        }

        dbContext.StudentCourses.Add(new StudentCourse
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentId = request.UserId,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToAssignmentUserResponse(student, DateTime.UtcNow));
    }

    [HttpGet("courses/{courseId:guid}/teachers")]
    public async Task<ActionResult<IReadOnlyList<CourseAssignmentUserResponse>>> GetCourseTeachers(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var courseExists = await dbContext.Courses.AnyAsync(x => x.Id == courseId, cancellationToken);
        if (!courseExists)
        {
            return NotFound(new ErrorResponse("Ders bulunamadi."));
        }

        var teachers = await dbContext.TeacherCourses
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .OrderBy(x => x.Teacher.FullName)
            .Select(x => new CourseAssignmentUserResponse(
                x.Teacher.Id,
                x.Teacher.FullName,
                x.Teacher.Email,
                x.Teacher.Role.ToString(),
                RoleDisplayNames.GetDisplayName(x.Teacher.Role),
                x.Teacher.IsActive,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(teachers);
    }

    [HttpGet("courses/{courseId:guid}/students")]
    public async Task<ActionResult<IReadOnlyList<CourseAssignmentUserResponse>>> GetCourseStudents(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var courseExists = await dbContext.Courses.AnyAsync(x => x.Id == courseId, cancellationToken);
        if (!courseExists)
        {
            return NotFound(new ErrorResponse("Ders bulunamadi."));
        }

        var students = await dbContext.StudentCourses
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .OrderBy(x => x.Student.FullName)
            .Select(x => new CourseAssignmentUserResponse(
                x.Student.Id,
                x.Student.FullName,
                x.Student.Email,
                x.Student.Role.ToString(),
                RoleDisplayNames.GetDisplayName(x.Student.Role),
                x.Student.IsActive,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(students);
    }

    [HttpGet("results")]
    public async Task<ActionResult<IReadOnlyList<ManagerResultResponse>>> GetResults(CancellationToken cancellationToken)
    {
        var results = await dbContext.StudentExams
            .AsNoTracking()
            .Where(x => x.Status == StudentExamStatus.Submitted)
            .OrderByDescending(x => x.SubmittedAt)
            .Select(x => new ManagerResultResponse(
                x.Id,
                x.ExamId,
                x.Exam.Title,
                x.Exam.Course.Name,
                x.Exam.Teacher.FullName,
                x.Student.FullName,
                x.Student.Email,
                x.TotalQuestionCount,
                x.CorrectCount,
                x.WrongCount,
                x.BlankCount,
                x.Score,
                x.SubmittedAt!.Value))
            .ToListAsync(cancellationToken);

        return Ok(results);
    }

    [HttpGet("results/{studentExamId:guid}")]
    public async Task<ActionResult<ManagerResultDetailResponse>> GetResultDetail(
        Guid studentExamId,
        CancellationToken cancellationToken)
    {
        var result = await dbContext.StudentExams
            .AsNoTracking()
            .Include(x => x.Exam)
                .ThenInclude(x => x.Course)
            .Include(x => x.Exam)
                .ThenInclude(x => x.Teacher)
            .Include(x => x.Student)
            .Include(x => x.Answers)
                .ThenInclude(x => x.SelectedOption)
            .FirstOrDefaultAsync(x => x.Id == studentExamId && x.Status == StudentExamStatus.Submitted, cancellationToken);

        if (result is null)
        {
            return NotFound(new ErrorResponse("Sonuc bulunamadi."));
        }

        var questions = await BuildResultQuestionsAsync(result, cancellationToken);

        return Ok(new ManagerResultDetailResponse(
            result.Id,
            result.Exam.Title,
            result.Exam.Course.Name,
            result.Exam.Teacher.FullName,
            result.Student.FullName,
            result.Student.Email,
            result.TotalQuestionCount,
            result.CorrectCount,
            result.WrongCount,
            result.BlankCount,
            result.Score,
            result.SubmittedAt!.Value,
            questions));
    }

    private async Task<ActionResult<ManagerUserResponse>> CreateUserAsync(
        CreateManagerUserRequest request,
        UserRole role,
        CancellationToken cancellationToken)
    {
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest(new ErrorResponse("Ad soyad zorunludur."));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new ErrorResponse("E-posta zorunludur."));
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return BadRequest(new ErrorResponse("Sifre en az 8 karakter olmalidir."));
        }

        var emailExists = await dbContext.AppUsers.AnyAsync(x => x.Email == email, cancellationToken);
        if (emailExists)
        {
            return BadRequest(new ErrorResponse("Bu e-posta adresi zaten kullaniliyor."));
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            PasswordHash = passwordHashService.HashPassword(request.Password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(role == UserRole.Teacher ? nameof(GetTeachers) : nameof(GetStudents), new { id = user.Id }, ToUserResponse(user));
    }

    private async Task<IReadOnlyList<ManagerUserResponse>> GetUsersByRoleAsync(
        UserRole role,
        CancellationToken cancellationToken)
    {
        return await dbContext.AppUsers
            .AsNoTracking()
            .Where(x => x.Role == role)
            .OrderBy(x => x.FullName)
            .Select(x => ToUserResponse(x))
            .ToListAsync(cancellationToken);
    }

    private async Task<Course?> GetActiveCourseAsync(Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.Courses
            .FirstOrDefaultAsync(x => x.Id == courseId && x.IsActive, cancellationToken);
    }

    private async Task<IReadOnlyList<ManagerResultQuestionResponse>> BuildResultQuestionsAsync(
        StudentExam result,
        CancellationToken cancellationToken)
    {
        var questions = await dbContext.ExamQuestions
            .AsNoTracking()
            .Where(x => x.ExamId == result.ExamId)
            .OrderBy(x => x.OrderNo)
            .Select(x => new
            {
                x.QuestionId,
                QuestionText = x.Question.Text,
                CorrectOption = x.Question.Options
                    .Where(o => o.IsCorrect)
                    .Select(o => new { o.Id, o.Text })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return questions
            .Select(question =>
            {
                var answer = result.Answers.FirstOrDefault(x => x.QuestionId == question.QuestionId);
                var isBlank = answer is null;
                var isCorrect = !isBlank && answer!.SelectedOptionId == question.CorrectOption?.Id;

                return new ManagerResultQuestionResponse(
                    question.QuestionText,
                    answer?.SelectedOption.Text,
                    question.CorrectOption?.Text ?? string.Empty,
                    isCorrect,
                    isBlank);
            })
            .ToList();
    }

    private static ManagerUserResponse ToUserResponse(AppUser user)
    {
        return new ManagerUserResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            RoleDisplayNames.GetDisplayName(user.Role),
            user.IsActive,
            user.CreatedAt);
    }

    private static CourseResponse ToCourseResponse(Course course)
    {
        return new CourseResponse(
            course.Id,
            course.Name,
            course.Code,
            course.Description,
            course.IsActive,
            course.CreatedAt);
    }

    private static CourseAssignmentUserResponse ToAssignmentUserResponse(AppUser user, DateTime assignedAt)
    {
        return new CourseAssignmentUserResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            RoleDisplayNames.GetDisplayName(user.Role),
            user.IsActive,
            assignedAt);
    }
}

public sealed record ManagerDashboardResponse(
    int TotalTeacherCount,
    int TotalStudentCount,
    int TotalCourseCount,
    int TotalExamCount);

public sealed record CreateManagerUserRequest(
    string FullName,
    string Email,
    string Password);

public sealed record ManagerUserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string RoleDisplayName,
    bool IsActive,
    DateTime CreatedAt);

public sealed record CreateCourseRequest(
    string Name,
    string Code,
    string Description);

public sealed record CourseResponse(
    Guid Id,
    string Name,
    string Code,
    string Description,
    bool IsActive,
    DateTime CreatedAt);

public sealed record AssignUserToCourseRequest(Guid UserId);

public sealed record CourseAssignmentUserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string RoleDisplayName,
    bool IsActive,
    DateTime AssignedAt);

public sealed record ManagerResultResponse(
    Guid StudentExamId,
    Guid ExamId,
    string ExamTitle,
    string CourseName,
    string TeacherFullName,
    string StudentFullName,
    string StudentEmail,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt);

public sealed record ManagerResultDetailResponse(
    Guid StudentExamId,
    string ExamTitle,
    string CourseName,
    string TeacherFullName,
    string StudentFullName,
    string StudentEmail,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt,
    IReadOnlyList<ManagerResultQuestionResponse> Questions);

public sealed record ManagerResultQuestionResponse(
    string QuestionText,
    string? SelectedOptionText,
    string CorrectOptionText,
    bool IsCorrect,
    bool IsBlank);
