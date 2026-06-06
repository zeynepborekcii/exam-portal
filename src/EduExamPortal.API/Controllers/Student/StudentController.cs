using System.Security.Claims;
using EduExamPortal.Domain.Exams;
using EduExamPortal.Domain.StudentExams;
using EduExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduExamPortal.API.Controllers.Student;

[ApiController]
[Authorize(Policy = "StudentOnly")]
[Route("api/student")]
public sealed class StudentController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<StudentDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var courseCount = await dbContext.StudentCourses
            .AsNoTracking()
            .CountAsync(x => x.StudentId == studentId && x.Course.IsActive, cancellationToken);

        var publishedExamCount = await GetAccessiblePublishedExamQuery(studentId.Value)
            .CountAsync(cancellationToken);

        var publishedResultCount = await dbContext.StudentExams
            .AsNoTracking()
            .CountAsync(x => x.StudentId == studentId && x.Status == StudentExamStatus.Submitted, cancellationToken);

        return Ok(new StudentDashboardResponse(courseCount, publishedExamCount, publishedResultCount));
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IReadOnlyList<StudentCourseResponse>>> GetCourses(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var courses = await dbContext.StudentCourses
            .AsNoTracking()
            .Where(x => x.StudentId == studentId && x.Course.IsActive)
            .OrderBy(x => x.Course.Name)
            .Select(x => new StudentCourseResponse(
                x.Course.Id,
                x.Course.Name,
                x.Course.Code,
                x.Course.Description,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpGet("exams")]
    public async Task<ActionResult<IReadOnlyList<StudentExamListResponse>>> GetExams(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var now = DateTime.Now;
        var exams = await GetAccessiblePublishedExamQuery(studentId.Value)
            .GroupJoin(
                dbContext.StudentExams.AsNoTracking().Where(se => se.StudentId == studentId),
                exam => exam.Id,
                studentExam => studentExam.ExamId,
                (exam, studentExams) => new { Exam = exam, StudentExam = studentExams.FirstOrDefault() })
            .OrderBy(x => x.Exam.StartDate)
            .Select(x => new
            {
                x.Exam.Id,
                x.Exam.CourseId,
                x.Exam.Course.Name,
                x.Exam.Course.Code,
                x.Exam.Title,
                x.Exam.Description,
                x.Exam.StartDate,
                x.Exam.EndDate,
                x.Exam.DurationMinutes,
                QuestionCount = x.Exam.ExamQuestions.Count,
                StudentExamId = x.StudentExam == null ? (Guid?)null : x.StudentExam.Id,
                StudentStatus = x.StudentExam == null ? (StudentExamStatus?)null : x.StudentExam.Status,
                StartedAt = x.StudentExam == null ? (DateTime?)null : x.StudentExam.StartedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(exams
            .Select(x =>
            {
                var access = GetExamAccess(now, x.StartDate, x.EndDate, x.StudentStatus);

                return new StudentExamListResponse(
                    x.Id,
                    x.CourseId,
                    x.Name,
                    x.Code,
                    x.Title,
                    x.Description,
                    x.StartDate,
                    x.EndDate,
                    x.DurationMinutes,
                    x.QuestionCount,
                    x.StudentExamId,
                    access.Status,
                    access.CanEnterWaitingRoom,
                    access.CanStartExam,
                    access.CanContinueExam,
                    access.CanViewResult,
                    access.SecondsUntilStart);
            })
            .ToList());
    }

    [HttpGet("exams/{examId:guid}")]
    public async Task<ActionResult<StudentExamDetailResponse>> GetExam(Guid examId, CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var exam = await GetAccessiblePublishedExamQuery(studentId.Value)
            .AsNoTracking()
            .Where(x => x.Id == examId)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                CourseName = x.Course.Name,
                CourseCode = x.Course.Code,
                x.Title,
                x.Description,
                x.StartDate,
                x.EndDate,
                x.DurationMinutes,
                QuestionCount = x.ExamQuestions.Count
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exam is null)
        {
            return NotFound(new StudentErrorResponse("Sinav bulunamadi."));
        }

        var studentExam = await dbContext.StudentExams
            .AsNoTracking()
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.ExamId == examId, cancellationToken);

        var now = DateTime.Now;
        var access = GetExamAccess(
            now,
            exam.StartDate,
            exam.EndDate,
            studentExam?.Status);

        if (studentExam is null || studentExam.Status == StudentExamStatus.Submitted || now < exam.StartDate)
        {
            return Ok(new StudentExamDetailResponse(
                studentExam?.Id,
                exam.Id,
                exam.CourseId,
                exam.CourseName,
                exam.CourseCode,
                exam.Title,
                exam.Description,
                exam.StartDate,
                exam.EndDate,
                exam.DurationMinutes,
                exam.QuestionCount,
                access.Status,
                access.CanEnterWaitingRoom,
                access.CanStartExam,
                access.CanContinueExam,
                access.CanViewResult,
                access.SecondsUntilStart,
                null,
                null,
                studentExam is null || now < exam.StartDate ? access.SecondsUntilStart : 0,
                false,
                [],
                []));
        }

        return Ok(await BuildExamSessionResponseAsync(studentExam, cancellationToken));
    }

    [HttpPost("exams/{examId:guid}/start")]
    public async Task<ActionResult<StudentExamSessionResponse>> StartExam(Guid examId, CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var exam = await GetAccessiblePublishedExamQuery(studentId.Value)
            .Include(x => x.ExamQuestions)
            .FirstOrDefaultAsync(x => x.Id == examId, cancellationToken);

        if (exam is null)
        {
            return NotFound(new StudentErrorResponse("Sinav bulunamadi."));
        }

        var now = DateTime.Now;
        if (!CanStartExam(now, exam))
        {
            return BadRequest(new StudentErrorResponse("Sinav su anda erisime acik degil."));
        }

        var existing = await dbContext.StudentExams
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.ExamId == examId, cancellationToken);

        if (existing?.Status == StudentExamStatus.Submitted)
        {
            return BadRequest(new StudentErrorResponse("Teslim edilmis sinava tekrar girilemez."));
        }

        if (existing is null)
        {
            existing = new StudentExam
            {
                Id = Guid.NewGuid(),
                StudentId = studentId.Value,
                ExamId = examId,
                StartedAt = DateTime.Now,
                Status = StudentExamStatus.InProgress,
                TotalQuestionCount = exam.ExamQuestions.Count,
                CorrectCount = 0,
                WrongCount = 0,
                BlankCount = exam.ExamQuestions.Count,
                Score = 0,
                CreatedAt = DateTime.Now
            };

            dbContext.StudentExams.Add(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(await BuildExamSessionResponseAsync(existing, cancellationToken));
    }

    [HttpPost("exams/{examId:guid}/answer")]
    public async Task<ActionResult<StudentAnswerResponse>> SaveAnswer(
        Guid examId,
        [FromBody] SaveStudentAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var studentExam = await dbContext.StudentExams
            .Include(x => x.Exam)
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.ExamId == examId, cancellationToken);

        if (studentExam is null)
        {
            return BadRequest(new StudentErrorResponse("Sinav once baslatilmalidir."));
        }

        if (studentExam.Status == StudentExamStatus.Submitted)
        {
            return BadRequest(new StudentErrorResponse("Teslim edilmis sinavda cevap degistirilemez."));
        }

        if (DateTime.Now > GetActualExpireAt(studentExam.StartedAt, studentExam.Exam))
        {
            return BadRequest(new StudentErrorResponse("Sınav süreniz dolduğu için cevap kaydedilemez."));
        }

        var examQuestionExists = await dbContext.ExamQuestions
            .AsNoTracking()
            .AnyAsync(x => x.ExamId == examId && x.QuestionId == request.QuestionId, cancellationToken);

        if (!examQuestionExists)
        {
            return BadRequest(new StudentErrorResponse("Bu soru sinava ait degil."));
        }

        var optionExists = await dbContext.QuestionOptions
            .AsNoTracking()
            .AnyAsync(x => x.Id == request.SelectedOptionId && x.QuestionId == request.QuestionId, cancellationToken);

        if (!optionExists)
        {
            return BadRequest(new StudentErrorResponse("Secilen cevap bu soruya ait degil."));
        }

        var answer = studentExam.Answers.FirstOrDefault(x => x.QuestionId == request.QuestionId);
        if (answer is null)
        {
            answer = new StudentAnswer
            {
                Id = Guid.NewGuid(),
                StudentExamId = studentExam.Id,
                QuestionId = request.QuestionId,
                SelectedOptionId = request.SelectedOptionId,
                AnsweredAt = DateTime.Now
            };
            dbContext.StudentAnswers.Add(answer);
        }
        else
        {
            answer.SelectedOptionId = request.SelectedOptionId;
            answer.AnsweredAt = DateTime.Now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var answeredQuestionCount = await dbContext.StudentAnswers
            .AsNoTracking()
            .CountAsync(x => x.StudentExamId == studentExam.Id, cancellationToken);

        return Ok(new StudentAnswerResponse(true, answeredQuestionCount, studentExam.TotalQuestionCount));
    }

    [HttpPost("exams/{examId:guid}/submit")]
    public async Task<ActionResult<StudentExamResultResponse>> SubmitExam(Guid examId, CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var studentExam = await dbContext.StudentExams
            .Include(x => x.Exam)
                .ThenInclude(x => x.Course)
            .Include(x => x.Answers)
            .FirstOrDefaultAsync(x => x.StudentId == studentId && x.ExamId == examId, cancellationToken);

        if (studentExam is null)
        {
            return BadRequest(new StudentErrorResponse("Sinav once baslatilmalidir."));
        }

        if (studentExam.Status != StudentExamStatus.Submitted)
        {
            await GradeAndSubmitAsync(studentExam, cancellationToken);
        }

        return Ok(ToResultResponse(studentExam));
    }

    [HttpGet("results")]
    public async Task<ActionResult<IReadOnlyList<StudentExamResultResponse>>> GetResults(CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var results = await dbContext.StudentExams
            .AsNoTracking()
            .Where(x => x.StudentId == studentId && x.Status == StudentExamStatus.Submitted)
            .OrderByDescending(x => x.SubmittedAt)
            .Select(x => new StudentExamResultResponse(
                x.Id,
                x.Exam.Title,
                x.Exam.Course.Name,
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
    public async Task<ActionResult<StudentExamResultDetailResponse>> GetResultDetail(
        Guid studentExamId,
        CancellationToken cancellationToken)
    {
        var studentId = GetCurrentUserId();
        if (studentId is null)
        {
            return Unauthorized(new StudentErrorResponse("Token gecersiz."));
        }

        var studentExam = await dbContext.StudentExams
            .AsNoTracking()
            .Where(x => x.Id == studentExamId && x.StudentId == studentId && x.Status == StudentExamStatus.Submitted)
            .Select(x => new
            {
                x.Id,
                x.Exam.Title,
                CourseName = x.Exam.Course.Name,
                x.TotalQuestionCount,
                x.CorrectCount,
                x.WrongCount,
                x.BlankCount,
                x.Score,
                SubmittedAt = x.SubmittedAt!.Value,
                Questions = x.Exam.ExamQuestions
                    .OrderBy(eq => eq.OrderNo)
                    .Select(eq => new
                    {
                        eq.OrderNo,
                        eq.QuestionId,
                        eq.Question.Text,
                        CorrectOption = eq.Question.Options
                            .Where(o => o.IsCorrect)
                            .Select(o => new { o.Id, o.Text })
                            .FirstOrDefault(),
                        SelectedOption = x.Answers
                            .Where(a => a.QuestionId == eq.QuestionId)
                            .Select(a => new { a.SelectedOption.Id, a.SelectedOption.Text })
                            .FirstOrDefault()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (studentExam is null)
        {
            return NotFound(new StudentErrorResponse("Sonuc bulunamadi."));
        }

        return Ok(new StudentExamResultDetailResponse(
            studentExam.Id,
            studentExam.Title,
            studentExam.CourseName,
            studentExam.TotalQuestionCount,
            studentExam.CorrectCount,
            studentExam.WrongCount,
            studentExam.BlankCount,
            studentExam.Score,
            studentExam.SubmittedAt,
            studentExam.Questions
                .Select(q => new StudentExamResultQuestionResponse(
                    q.QuestionId,
                    q.Text,
                    q.SelectedOption?.Id,
                    q.SelectedOption?.Text,
                    q.CorrectOption?.Id ?? Guid.Empty,
                    q.CorrectOption?.Text ?? string.Empty,
                    GetResultStatus(q.SelectedOption?.Id, q.CorrectOption?.Id),
                    q.OrderNo))
                .ToList()));
    }

    private async Task GradeAndSubmitAsync(StudentExam studentExam, CancellationToken cancellationToken)
    {
        var totalQuestionCount = await dbContext.ExamQuestions
            .AsNoTracking()
            .CountAsync(x => x.ExamId == studentExam.ExamId, cancellationToken);

        var correctOptionIds = await dbContext.ExamQuestions
            .AsNoTracking()
            .Where(x => x.ExamId == studentExam.ExamId)
            .SelectMany(x => x.Question.Options.Where(option => option.IsCorrect).Select(option => option.Id))
            .ToListAsync(cancellationToken);

        var answerOptionIds = studentExam.Answers
            .Select(x => x.SelectedOptionId)
            .ToList();

        var correctCount = answerOptionIds.Count(correctOptionIds.Contains);
        var answeredCount = answerOptionIds.Count;
        var wrongCount = answeredCount - correctCount;
        var blankCount = totalQuestionCount - answeredCount;
        var score = totalQuestionCount == 0
            ? 0
            : Math.Round((decimal)correctCount / totalQuestionCount * 100, 2);

        studentExam.TotalQuestionCount = totalQuestionCount;
        studentExam.CorrectCount = correctCount;
        studentExam.WrongCount = wrongCount;
        studentExam.BlankCount = blankCount;
        studentExam.Score = score;
        studentExam.SubmittedAt = DateTime.Now;
        studentExam.Status = StudentExamStatus.Submitted;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<StudentExamSessionResponse> BuildExamSessionResponseAsync(
        StudentExam studentExam,
        CancellationToken cancellationToken)
    {
        var exam = await dbContext.Exams
            .AsNoTracking()
            .Where(x => x.Id == studentExam.ExamId)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                x.Course.Name,
                x.Course.Code,
                x.Title,
                x.Description,
                x.StartDate,
                x.EndDate,
                x.DurationMinutes,
                Questions = x.ExamQuestions
                    .OrderBy(eq => eq.OrderNo)
                    .Select(eq => new StudentExamQuestionResponse(
                        eq.Question.Id,
                        eq.Question.Text,
                        eq.OrderNo,
                        eq.Question.Options
                            .OrderBy(o => o.Id)
                            .Select(o => new StudentExamQuestionOptionResponse(o.Id, o.Text))
                            .ToList()))
                    .ToList()
            })
            .FirstAsync(cancellationToken);

        var answers = await dbContext.StudentAnswers
            .AsNoTracking()
            .Where(x => x.StudentExamId == studentExam.Id)
            .Select(x => new StudentExistingAnswerResponse(x.QuestionId, x.SelectedOptionId))
            .ToListAsync(cancellationToken);

        var now = DateTime.Now;
        var actualExpireAt = GetActualExpireAt(
            studentExam.StartedAt,
            new Exam { EndDate = exam.EndDate, DurationMinutes = exam.DurationMinutes });
        var plannedExpireAt = studentExam.StartedAt.AddMinutes(exam.DurationMinutes);
        var remainingSeconds = GetRemainingSeconds(now, actualExpireAt);

        return new StudentExamSessionResponse(
            studentExam.Id,
            exam.Id,
            exam.CourseId,
            exam.Name,
            exam.Code,
            exam.Title,
            exam.Description,
            exam.StartDate,
            exam.EndDate,
            exam.DurationMinutes,
            studentExam.StartedAt,
            actualExpireAt,
            remainingSeconds,
            plannedExpireAt > exam.EndDate,
            exam.Questions.Count,
            StudentExamUiStatus.InProgress.ToString(),
            false,
            remainingSeconds > 0,
            remainingSeconds > 0,
            false,
            0,
            exam.Questions,
            answers);
    }

    private IQueryable<Exam> GetAccessiblePublishedExamQuery(Guid studentId)
    {
        return dbContext.Exams
            .Where(x => x.IsPublished &&
                        x.Course.IsActive &&
                        dbContext.StudentCourses.Any(sc =>
                            sc.StudentId == studentId &&
                            sc.CourseId == x.CourseId &&
                            sc.Course.IsActive));
    }

    private static DateTime GetActualExpireAt(DateTime startedAt, Exam exam)
    {
        var studentExpireAt = startedAt.AddMinutes(exam.DurationMinutes);
        return studentExpireAt <= exam.EndDate ? studentExpireAt : exam.EndDate;
    }

    private static int GetRemainingSeconds(DateTime now, DateTime actualExpireAt)
    {
        return Math.Max(0, (int)Math.Ceiling((actualExpireAt - now).TotalSeconds));
    }

    private static bool CanStartExam(DateTime now, Exam exam)
    {
        return exam.IsPublished && now >= exam.StartDate && now <= exam.EndDate;
    }

    private static StudentExamAccess GetExamAccess(
        DateTime now,
        DateTime startDate,
        DateTime endDate,
        StudentExamStatus? studentStatus)
    {
        var secondsUntilStart = Math.Max(0, (int)Math.Ceiling((startDate - now).TotalSeconds));
        var canEnterWaitingRoom = now < startDate && startDate - now <= TimeSpan.FromMinutes(1);
        var canStartExam = now >= startDate && now <= endDate && studentStatus != StudentExamStatus.Submitted;
        var canContinueExam = studentStatus == StudentExamStatus.InProgress && canStartExam;
        var canViewResult = studentStatus == StudentExamStatus.Submitted;

        if (studentStatus == StudentExamStatus.Submitted)
        {
            return new StudentExamAccess(
                StudentExamUiStatus.Submitted.ToString(),
                false,
                false,
                false,
                canViewResult,
                secondsUntilStart);
        }

        if (studentStatus == StudentExamStatus.InProgress)
        {
            return new StudentExamAccess(
                StudentExamUiStatus.InProgress.ToString(),
                false,
                canStartExam,
                canContinueExam,
                false,
                secondsUntilStart);
        }

        if (now < startDate)
        {
            return new StudentExamAccess(
                canEnterWaitingRoom ? StudentExamUiStatus.WaitingRoomOpen.ToString() : StudentExamUiStatus.NotOpenYet.ToString(),
                canEnterWaitingRoom,
                false,
                false,
                false,
                secondsUntilStart);
        }

        if (now > endDate)
        {
            return new StudentExamAccess(
                StudentExamUiStatus.Closed.ToString(),
                false,
                false,
                false,
                false,
                secondsUntilStart);
        }

        return new StudentExamAccess(
            StudentExamUiStatus.NotStarted.ToString(),
            false,
            canStartExam,
            false,
            false,
            secondsUntilStart);
    }

    private static string GetResultStatus(Guid? selectedOptionId, Guid? correctOptionId)
    {
        if (selectedOptionId is null)
        {
            return "Blank";
        }

        return selectedOptionId == correctOptionId ? "Correct" : "Wrong";
    }

    private static StudentExamResultResponse ToResultResponse(StudentExam studentExam)
    {
        return new StudentExamResultResponse(
            studentExam.Id,
            studentExam.Exam.Title,
            studentExam.Exam.Course.Name,
            studentExam.TotalQuestionCount,
            studentExam.CorrectCount,
            studentExam.WrongCount,
            studentExam.BlankCount,
            studentExam.Score,
            studentExam.SubmittedAt!.Value);
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdValue, out var userId) ? userId : null;
    }
}

public enum StudentExamUiStatus
{
    NotStarted = 1,
    InProgress = 2,
    Submitted = 3,
    NotOpenYet = 4,
    Closed = 5,
    WaitingRoomOpen = 6
}

public sealed record StudentExamAccess(
    string Status,
    bool CanEnterWaitingRoom,
    bool CanStartExam,
    bool CanContinueExam,
    bool CanViewResult,
    int SecondsUntilStart);

public sealed record StudentDashboardResponse(
    int TotalCourseCount,
    int PublishedExamCount,
    int PublishedResultCount);

public sealed record StudentCourseResponse(
    Guid Id,
    string Name,
    string Code,
    string Description,
    DateTime AssignedAt);

public sealed record StudentExamListResponse(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    int QuestionCount,
    Guid? StudentExamId,
    string Status,
    bool CanEnterWaitingRoom,
    bool CanStartExam,
    bool CanContinueExam,
    bool CanViewResult,
    int SecondsUntilStart);

public sealed record StudentExamDetailResponse(
    Guid? StudentExamId,
    Guid ExamId,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    int QuestionCount,
    string Status,
    bool CanEnterWaitingRoom,
    bool CanStartExam,
    bool CanContinueExam,
    bool CanViewResult,
    int SecondsUntilStart,
    DateTime? StartedAt,
    DateTime? ActualExpireAt,
    int RemainingSeconds,
    bool IsDurationShortened,
    IReadOnlyList<StudentExamQuestionResponse> Questions,
    IReadOnlyList<StudentExistingAnswerResponse> ExistingAnswers);

public sealed record StudentExamSessionResponse(
    Guid StudentExamId,
    Guid ExamId,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    DateTime StartedAt,
    DateTime ActualExpireAt,
    int RemainingSeconds,
    bool IsDurationShortened,
    int TotalQuestionCount,
    string Status,
    bool CanEnterWaitingRoom,
    bool CanStartExam,
    bool CanContinueExam,
    bool CanViewResult,
    int SecondsUntilStart,
    IReadOnlyList<StudentExamQuestionResponse> Questions,
    IReadOnlyList<StudentExistingAnswerResponse> ExistingAnswers);

public sealed record StudentExamQuestionResponse(
    Guid QuestionId,
    string Text,
    int OrderNo,
    IReadOnlyList<StudentExamQuestionOptionResponse> Options);

public sealed record StudentExamQuestionOptionResponse(
    Guid OptionId,
    string Text);

public sealed record StudentExistingAnswerResponse(
    Guid QuestionId,
    Guid SelectedOptionId);

public sealed record SaveStudentAnswerRequest(
    Guid QuestionId,
    Guid SelectedOptionId);

public sealed record StudentAnswerResponse(
    bool Success,
    int AnsweredQuestionCount,
    int TotalQuestionCount);

public sealed record StudentExamResultResponse(
    Guid StudentExamId,
    string ExamTitle,
    string CourseName,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt);

public sealed record StudentExamResultDetailResponse(
    Guid StudentExamId,
    string ExamTitle,
    string CourseName,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt,
    IReadOnlyList<StudentExamResultQuestionResponse> Questions);

public sealed record StudentExamResultQuestionResponse(
    Guid QuestionId,
    string Text,
    Guid? SelectedOptionId,
    string? SelectedOptionText,
    Guid CorrectOptionId,
    string CorrectOptionText,
    string Status,
    int OrderNo);

public sealed record StudentErrorResponse(string Message);
