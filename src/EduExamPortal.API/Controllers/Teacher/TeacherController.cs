using System.Globalization;
using System.Security.Claims;
using System.Text;
using EduExamPortal.Domain.Exams;
using EduExamPortal.Domain.Questions;
using EduExamPortal.Domain.StudentExams;
using EduExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduExamPortal.API.Controllers.Teacher;

[ApiController]
[Authorize(Policy = "TeacherOnly")]
[Route("api/teacher")]
public sealed class TeacherController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<TeacherDashboardResponse>> GetDashboard(CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var courseCount = await dbContext.TeacherCourses
            .AsNoTracking()
            .CountAsync(x => x.TeacherId == teacherId && x.Course.IsActive, cancellationToken);

        var questionCount = await dbContext.Questions
            .AsNoTracking()
            .CountAsync(x => x.TeacherId == teacherId && x.IsActive && x.Course.IsActive, cancellationToken);

        var examCount = await dbContext.Exams
            .AsNoTracking()
            .CountAsync(x => x.TeacherId == teacherId && x.Course.IsActive, cancellationToken);

        var publishedExamCount = await dbContext.Exams
            .AsNoTracking()
            .CountAsync(x => x.TeacherId == teacherId && x.IsPublished && x.Course.IsActive, cancellationToken);

        return Ok(new TeacherDashboardResponse(
            courseCount,
            questionCount,
            examCount,
            publishedExamCount));
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IReadOnlyList<TeacherCourseResponse>>> GetCourses(CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var courses = await dbContext.TeacherCourses
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.Course.IsActive)
            .OrderBy(x => x.Course.Name)
            .Select(x => new TeacherCourseResponse(
                x.Course.Id,
                x.Course.Name,
                x.Course.Code,
                x.Course.Description))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpGet("questions")]
    public async Task<ActionResult<IReadOnlyList<TeacherQuestionResponse>>> GetQuestions(
        [FromQuery] Guid? courseId,
        [FromQuery] QuestionDifficulty? difficulty,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var query = dbContext.Questions
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.IsActive && x.Course.IsActive);

        if (courseId.HasValue)
        {
            var canAccessCourse = await CanAccessCourseAsync(teacherId.Value, courseId.Value, cancellationToken);
            if (!canAccessCourse)
            {
                return BadRequest(new TeacherErrorResponse("Bu derse erisim yetkiniz yok."));
            }

            query = query.Where(x => x.CourseId == courseId.Value);
        }

        if (difficulty.HasValue)
        {
            query = query.Where(x => x.Difficulty == difficulty.Value);
        }

        var questions = await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TeacherQuestionResponse(
                x.Id,
                x.CourseId,
                x.Course.Name,
                x.Course.Code,
                x.Text,
                x.Difficulty.ToString(),
                GetDifficultyDisplayName(x.Difficulty),
                x.IsActive,
                x.CreatedAt,
                x.Options
                    .OrderBy(o => o.Id)
                    .Select(o => new TeacherQuestionOptionResponse(o.Id, o.Text, o.IsCorrect))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Ok(questions);
    }

    [HttpPost("questions")]
    public async Task<ActionResult<TeacherQuestionResponse>> CreateQuestion(
        [FromBody] CreateTeacherQuestionRequest request,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var canAccessCourse = await CanAccessCourseAsync(teacherId.Value, request.CourseId, cancellationToken);
        if (!canAccessCourse)
        {
            return BadRequest(new TeacherErrorResponse("Sadece size atanmis aktif derslere soru ekleyebilirsiniz."));
        }

        var text = request.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return BadRequest(new TeacherErrorResponse("Soru metni zorunludur."));
        }

        var options = request.Options
            .Select((option, index) => new
            {
                Index = index,
                Text = option.Text.Trim(),
                option.IsCorrect
            })
            .Where(option => !string.IsNullOrWhiteSpace(option.Text))
            .ToList();

        if (options.Count < 2)
        {
            return BadRequest(new TeacherErrorResponse("En az 2 secenek eklenmelidir."));
        }

        if (options.Count(option => option.IsCorrect) != 1)
        {
            return BadRequest(new TeacherErrorResponse("Tam olarak 1 dogru secenek secilmelidir."));
        }

        var question = new Question
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            TeacherId = teacherId.Value,
            Text = text,
            Difficulty = request.Difficulty,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Options = options
                .Select(option => new QuestionOption
                {
                    Id = Guid.NewGuid(),
                    Text = option.Text,
                    IsCorrect = option.IsCorrect
                })
                .ToList()
        };

        dbContext.Questions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);

        var created = await dbContext.Questions
            .AsNoTracking()
            .Where(x => x.Id == question.Id)
            .Select(x => new TeacherQuestionResponse(
                x.Id,
                x.CourseId,
                x.Course.Name,
                x.Course.Code,
                x.Text,
                x.Difficulty.ToString(),
                GetDifficultyDisplayName(x.Difficulty),
                x.IsActive,
                x.CreatedAt,
                x.Options
                    .OrderBy(o => o.Id)
                    .Select(o => new TeacherQuestionOptionResponse(o.Id, o.Text, o.IsCorrect))
                    .ToList()))
            .FirstAsync(cancellationToken);

        return Ok(created);
    }

    [HttpGet("question-pool-summary")]
    public async Task<ActionResult<QuestionPoolSummaryResponse>> GetQuestionPoolSummary(
        [FromQuery] Guid courseId,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        if (courseId == Guid.Empty)
        {
            return BadRequest(new TeacherErrorResponse("Ders secimi zorunludur."));
        }

        var canAccessCourse = await CanAccessCourseAsync(teacherId.Value, courseId, cancellationToken);
        if (!canAccessCourse)
        {
            return BadRequest(new TeacherErrorResponse("Bu derse erisim yetkiniz yok."));
        }

        var counts = await dbContext.Questions
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.CourseId == courseId && x.IsActive && x.Course.IsActive)
            .GroupBy(x => x.Difficulty)
            .Select(x => new { Difficulty = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);

        var easyCount = counts.FirstOrDefault(x => x.Difficulty == QuestionDifficulty.Easy)?.Count ?? 0;
        var mediumCount = counts.FirstOrDefault(x => x.Difficulty == QuestionDifficulty.Medium)?.Count ?? 0;
        var hardCount = counts.FirstOrDefault(x => x.Difficulty == QuestionDifficulty.Hard)?.Count ?? 0;

        return Ok(new QuestionPoolSummaryResponse(
            easyCount,
            mediumCount,
            hardCount,
            easyCount + mediumCount + hardCount));
    }

    [HttpPost("exams/generate-from-pool")]
    public async Task<ActionResult<GenerateExamFromPoolResponse>> GenerateExamFromPool(
        [FromBody] GenerateExamFromPoolRequest request,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var validationError = ValidateExamRequest(request);
        if (validationError is not null)
        {
            return BadRequest(new TeacherErrorResponse(validationError));
        }

        var canAccessCourse = await CanAccessCourseAsync(teacherId.Value, request.CourseId, cancellationToken);
        if (!canAccessCourse)
        {
            return BadRequest(new TeacherErrorResponse("Sadece size atanmis aktif dersler icin sinav olusturabilirsiniz."));
        }

        var selectedQuestionsResult = await SelectQuestionsAsync(teacherId.Value, request, cancellationToken);
        if (selectedQuestionsResult.ErrorMessage is not null)
        {
            return BadRequest(new TeacherErrorResponse(selectedQuestionsResult.ErrorMessage));
        }

        var selectedQuestions = selectedQuestionsResult.Questions;
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            TeacherId = teacherId.Value,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            StartDate = ToUiDateTime(request.StartDate),
            EndDate = ToUiDateTime(request.EndDate),
            DurationMinutes = request.DurationMinutes,
            IsPublished = false,
            CreatedAt = DateTime.Now,
            ExamQuestions = selectedQuestions
                .Select((question, index) => new ExamQuestion
                {
                    Id = Guid.NewGuid(),
                    QuestionId = question.Id,
                    OrderNo = index + 1
                })
                .ToList()
        };

        dbContext.Exams.Add(exam);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToGenerateExamResponse(exam.Id, exam.Title, selectedQuestions));
    }

    [HttpGet("exams")]
    public async Task<ActionResult<IReadOnlyList<TeacherExamListResponse>>> GetExams(CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var exams = await dbContext.Exams
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.Course.IsActive)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TeacherExamListResponse(
                x.Id,
                x.CourseId,
                x.Course.Name,
                x.Course.Code,
                x.Title,
                x.StartDate,
                x.EndDate,
                x.DurationMinutes,
                x.IsPublished,
                x.ExamQuestions.Count))
            .ToListAsync(cancellationToken);

        return Ok(exams);
    }

    [HttpGet("exams/{examId:guid}")]
    public async Task<ActionResult<TeacherExamDetailResponse>> GetExam(Guid examId, CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var exam = await dbContext.Exams
            .AsNoTracking()
            .Where(x => x.Id == examId && x.TeacherId == teacherId && x.Course.IsActive)
            .Select(x => new TeacherExamDetailResponse(
                x.Id,
                x.CourseId,
                x.Course.Name,
                x.Course.Code,
                x.Title,
                x.Description,
                x.StartDate,
                x.EndDate,
                x.DurationMinutes,
                x.IsPublished,
                x.ExamQuestions.Count(eq => eq.Question.Difficulty == QuestionDifficulty.Easy),
                x.ExamQuestions.Count(eq => eq.Question.Difficulty == QuestionDifficulty.Medium),
                x.ExamQuestions.Count(eq => eq.Question.Difficulty == QuestionDifficulty.Hard),
                x.ExamQuestions.Count,
                x.ExamQuestions
                    .OrderBy(eq => eq.OrderNo)
                    .Select(eq => new GeneratedExamQuestionResponse(
                        eq.Question.Id,
                        eq.Question.Text,
                        eq.Question.Difficulty.ToString(),
                        GetDifficultyDisplayName(eq.Question.Difficulty),
                        eq.OrderNo))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return exam is null ? NotFound(new TeacherErrorResponse("Sinav bulunamadi.")) : Ok(exam);
    }

    [HttpGet("exams/{examId:guid}/pdf")]
    public async Task<ActionResult> DownloadExamPdf(Guid examId, CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var exam = await dbContext.Exams
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Course)
            .Include(x => x.Teacher)
            .Include(x => x.ExamQuestions)
                .ThenInclude(x => x.Question)
                    .ThenInclude(x => x.Options)
            .FirstOrDefaultAsync(
                x => x.Id == examId && x.TeacherId == teacherId && x.Course.IsActive,
                cancellationToken);

        if (exam is null)
        {
            return NotFound(new TeacherErrorResponse("Sinav bulunamadi."));
        }

        var pdfBytes = BuildExamPdf(exam);
        var fileName = $"sinav-{ToSafeFileName(exam.Title)}.pdf";

        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("exams/{examId:guid}/publish")]
    public async Task<ActionResult> PublishExam(Guid examId, CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var exam = await dbContext.Exams
            .FirstOrDefaultAsync(x => x.Id == examId && x.TeacherId == teacherId, cancellationToken);

        if (exam is null)
        {
            return NotFound(new TeacherErrorResponse("Sinav bulunamadi."));
        }

        var hasStudentScheduleConflict = await HasPublishedStudentScheduleConflictAsync(exam, cancellationToken);
        if (hasStudentScheduleConflict)
        {
            return BadRequest(new TeacherErrorResponse("Bu sınav, aynı öğrenciye ait yayınlanmış başka bir sınavla saat aralığında çakışıyor."));
        }

        exam.IsPublished = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("exams/{examId:guid}/unpublish")]
    public async Task<ActionResult> UnpublishExam(Guid examId, CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var exam = await dbContext.Exams
            .FirstOrDefaultAsync(x => x.Id == examId && x.TeacherId == teacherId, cancellationToken);

        if (exam is null)
        {
            return NotFound(new TeacherErrorResponse("Sinav bulunamadi."));
        }

        exam.IsPublished = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("results")]
    public async Task<ActionResult<IReadOnlyList<TeacherResultResponse>>> GetResults(CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        return Ok(await GetSubmittedResultQuery(teacherId.Value)
            .OrderByDescending(x => x.SubmittedAt)
            .Select(x => new TeacherResultResponse(
                x.Id,
                x.ExamId,
                x.Exam.Title,
                x.Exam.Course.Name,
                x.Student.FullName,
                x.Student.Email,
                x.TotalQuestionCount,
                x.CorrectCount,
                x.WrongCount,
                x.BlankCount,
                x.Score,
                x.SubmittedAt!.Value))
            .ToListAsync(cancellationToken));
    }

    [HttpGet("exams/{examId:guid}/results")]
    public async Task<ActionResult<IReadOnlyList<TeacherResultResponse>>> GetExamResults(
        Guid examId,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var ownsExam = await dbContext.Exams
            .AsNoTracking()
            .AnyAsync(x => x.Id == examId && x.TeacherId == teacherId, cancellationToken);

        if (!ownsExam)
        {
            return NotFound(new TeacherErrorResponse("Sinav bulunamadi."));
        }

        return Ok(await GetSubmittedResultQuery(teacherId.Value)
            .Where(x => x.ExamId == examId)
            .OrderByDescending(x => x.SubmittedAt)
            .Select(x => new TeacherResultResponse(
                x.Id,
                x.ExamId,
                x.Exam.Title,
                x.Exam.Course.Name,
                x.Student.FullName,
                x.Student.Email,
                x.TotalQuestionCount,
                x.CorrectCount,
                x.WrongCount,
                x.BlankCount,
                x.Score,
                x.SubmittedAt!.Value))
            .ToListAsync(cancellationToken));
    }

    [HttpGet("results/{studentExamId:guid}")]
    public async Task<ActionResult<TeacherResultDetailResponse>> GetResultDetail(
        Guid studentExamId,
        CancellationToken cancellationToken)
    {
        var teacherId = GetCurrentUserId();
        if (teacherId is null)
        {
            return Unauthorized(new TeacherErrorResponse("Token gecersiz."));
        }

        var result = await GetSubmittedResultQuery(teacherId.Value)
            .Include(x => x.Exam)
                .ThenInclude(x => x.Course)
            .Include(x => x.Student)
            .Include(x => x.Answers)
                .ThenInclude(x => x.SelectedOption)
            .FirstOrDefaultAsync(x => x.Id == studentExamId, cancellationToken);

        if (result is null)
        {
            return NotFound(new TeacherErrorResponse("Sonuc bulunamadi."));
        }

        var questions = await BuildResultQuestionsAsync(result, cancellationToken);

        return Ok(new TeacherResultDetailResponse(
            result.Id,
            result.Exam.Title,
            result.Exam.Course.Name,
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

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdValue, out var userId) ? userId : null;
    }

    private async Task<bool> CanAccessCourseAsync(Guid teacherId, Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.TeacherCourses
            .AsNoTracking()
            .AnyAsync(x => x.TeacherId == teacherId && x.CourseId == courseId && x.Course.IsActive, cancellationToken);
    }

    private async Task<bool> HasPublishedStudentScheduleConflictAsync(Exam exam, CancellationToken cancellationToken)
    {
        var examStudentIds = dbContext.StudentCourses
            .AsNoTracking()
            .Where(currentCourseStudent => currentCourseStudent.CourseId == exam.CourseId)
            .Select(currentCourseStudent => currentCourseStudent.StudentId);

        return await dbContext.Exams
            .AsNoTracking()
            .Where(existingExam =>
                existingExam.Id != exam.Id &&
                existingExam.IsPublished &&
                existingExam.StartDate < exam.EndDate &&
                exam.StartDate < existingExam.EndDate)
            .AnyAsync(existingExam => dbContext.StudentCourses
                .Any(studentCourse =>
                    studentCourse.CourseId == existingExam.CourseId &&
                    examStudentIds.Contains(studentCourse.StudentId)),
                cancellationToken);
    }

    private IQueryable<StudentExam> GetSubmittedResultQuery(Guid teacherId)
    {
        return dbContext.StudentExams
            .AsNoTracking()
            .Where(x => x.Status == StudentExamStatus.Submitted && x.Exam.TeacherId == teacherId);
    }

    private async Task<IReadOnlyList<TeacherResultQuestionResponse>> BuildResultQuestionsAsync(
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

                return new TeacherResultQuestionResponse(
                    question.QuestionText,
                    answer?.SelectedOption.Text,
                    question.CorrectOption?.Text ?? string.Empty,
                    isCorrect,
                    isBlank);
            })
            .ToList();
    }

    private static string? ValidateExamRequest(GenerateExamFromPoolRequest request)
    {
        if (request.CourseId == Guid.Empty)
        {
            return "Ders secimi zorunludur.";
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return "Sinav basligi zorunludur.";
        }

        if (request.QuestionCount < 1)
        {
            return "Soru sayisi en az 1 olmalidir.";
        }

        if (request.DurationMinutes < 1)
        {
            return "Sure en az 1 dakika olmalidir.";
        }

        if (ToUiDateTime(request.EndDate) <= ToUiDateTime(request.StartDate))
        {
            return "Bitis tarihi baslangic tarihinden sonra olmalidir.";
        }

        return null;
    }

    private async Task<QuestionSelectionResult> SelectQuestionsAsync(
        Guid teacherId,
        GenerateExamFromPoolRequest request,
        CancellationToken cancellationToken)
    {
        if (request.QuestionSourceDifficulty == QuestionSourceDifficulty.Mixed)
        {
            var easyNeeded = (int)Math.Floor(request.QuestionCount * 0.25);
            var hardNeeded = (int)Math.Floor(request.QuestionCount * 0.25);
            var mediumNeeded = request.QuestionCount - easyNeeded - hardNeeded;

            var easy = await GetRandomQuestionsAsync(teacherId, request.CourseId, QuestionDifficulty.Easy, easyNeeded, cancellationToken);
            var medium = await GetRandomQuestionsAsync(teacherId, request.CourseId, QuestionDifficulty.Medium, mediumNeeded, cancellationToken);
            var hard = await GetRandomQuestionsAsync(teacherId, request.CourseId, QuestionDifficulty.Hard, hardNeeded, cancellationToken);

            if (easy.Count < easyNeeded || medium.Count < mediumNeeded || hard.Count < hardNeeded)
            {
                return new QuestionSelectionResult(
                    [],
                    $"Karma sınav için yeterli soru bulunmuyor. Gerekli: {mediumNeeded} Orta, {hardNeeded} Zor, {easyNeeded} Kolay. Mevcut: {medium.Count} Orta, {hard.Count} Zor, {easy.Count} Kolay.");
            }

            return new QuestionSelectionResult(Shuffle([.. easy, .. medium, .. hard]), null);
        }

        var difficulty = (QuestionDifficulty)request.QuestionSourceDifficulty;
        var questions = await GetRandomQuestionsAsync(teacherId, request.CourseId, difficulty, request.QuestionCount, cancellationToken);
        if (questions.Count < request.QuestionCount)
        {
            return new QuestionSelectionResult(
                [],
                $"Seçilen havuzda yeterli soru bulunmuyor. İstenen soru sayısı: {request.QuestionCount}, mevcut soru sayısı: {questions.Count}");
        }

        return new QuestionSelectionResult(questions, null);
    }

    private async Task<List<Question>> GetRandomQuestionsAsync(
        Guid teacherId,
        Guid courseId,
        QuestionDifficulty difficulty,
        int count,
        CancellationToken cancellationToken)
    {
        if (count == 0)
        {
            return [];
        }

        return await dbContext.Questions
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId &&
                        x.CourseId == courseId &&
                        x.Difficulty == difficulty &&
                        x.IsActive &&
                        x.Course.IsActive)
            .OrderBy(_ => Guid.NewGuid())
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    private static List<Question> Shuffle(List<Question> questions)
    {
        return questions
            .OrderBy(_ => Guid.NewGuid())
            .ToList();
    }

    private static GenerateExamFromPoolResponse ToGenerateExamResponse(Guid examId, string title, IReadOnlyList<Question> selectedQuestions)
    {
        var generatedQuestions = selectedQuestions
            .Select((question, index) => new GeneratedExamQuestionResponse(
                question.Id,
                question.Text,
                question.Difficulty.ToString(),
                GetDifficultyDisplayName(question.Difficulty),
                index + 1))
            .ToList();

        return new GenerateExamFromPoolResponse(
            examId,
            title,
            selectedQuestions.Count,
            selectedQuestions.Count(x => x.Difficulty == QuestionDifficulty.Easy),
            selectedQuestions.Count(x => x.Difficulty == QuestionDifficulty.Medium),
            selectedQuestions.Count(x => x.Difficulty == QuestionDifficulty.Hard),
            generatedQuestions);
    }

    private static string GetDifficultyDisplayName(QuestionDifficulty difficulty)
    {
        return difficulty switch
        {
            QuestionDifficulty.Easy => "Kolay",
            QuestionDifficulty.Medium => "Orta",
            QuestionDifficulty.Hard => "Zor",
            _ => difficulty.ToString()
        };
    }

    private static byte[] BuildExamPdf(Exam exam)
    {
        var questions = exam.ExamQuestions
            .OrderBy(x => x.OrderNo)
            .ToList();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header()
                    .Text("EduExamPortal Sınav Formu")
                    .SemiBold()
                    .FontSize(18)
                    .FontColor(Colors.Blue.Darken3);

                page.Content().Column(column =>
                {
                    column.Spacing(14);

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(155);
                            columns.RelativeColumn();
                        });

                        AddInfoRow(table, "Sınav başlığı", exam.Title);
                        AddInfoRow(table, "Ders adı", exam.Course.Name);
                        AddInfoRow(table, "Ders kodu", exam.Course.Code);
                        AddInfoRow(table, "Öğretmen adı", exam.Teacher.FullName);
                        AddInfoRow(table, "Erişim başlangıç tarihi", FormatDate(exam.StartDate));
                        AddInfoRow(table, "Erişim bitiş tarihi", FormatDate(exam.EndDate));
                        AddInfoRow(table, "Sınav süresi", $"{exam.DurationMinutes} dk");
                        AddInfoRow(table, "Soru sayısı", questions.Count.ToString(CultureInfo.InvariantCulture));
                        AddInfoRow(table, "Durum", exam.IsPublished ? "Yayında" : "Taslak");
                    });

                    foreach (var examQuestion in questions)
                    {
                        column.Item().Element(container => ComposeQuestion(container, examQuestion));
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Sayfa ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
        }).GeneratePdf();
    }

    private static void ComposeQuestion(IContainer container, ExamQuestion examQuestion)
    {
        var question = examQuestion.Question;
        var optionLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var options = question.Options.OrderBy(x => x.Id).ToList();

        container
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(6);
                column.Item()
                    .Text($"{examQuestion.OrderNo}. {question.Text}")
                    .SemiBold()
                    .FontSize(11);

                column.Item()
                    .Text($"Zorluk seviyesi: {GetDifficultyDisplayName(question.Difficulty)}")
                    .FontColor(Colors.Grey.Darken2);

                for (var index = 0; index < options.Count; index++)
                {
                    var letter = index < optionLetters.Length
                        ? optionLetters[index].ToString()
                        : (index + 1).ToString(CultureInfo.InvariantCulture);
                    var correctMarker = options[index].IsCorrect ? " (Doğru cevap)" : string.Empty;

                    column.Item().Text($"{letter}) {options[index].Text}{correctMarker}");
                }
            });
    }

    private static void AddInfoRow(TableDescriptor table, string label, string value)
    {
        table.Cell().Element(InfoLabelCell).Text(label).SemiBold();
        table.Cell().Element(InfoValueCell).Text(value);
    }

    private static IContainer InfoLabelCell(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Background(Colors.Grey.Lighten4)
            .Padding(6);
    }

    private static IContainer InfoValueCell(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(6);
    }

    private static string FormatDate(DateTime dateTime)
    {
        return dateTime.ToString("dd.MM.yyyy HH:mm", CultureInfo.GetCultureInfo("tr-TR"));
    }

    private static string ToSafeFileName(string title)
    {
        var normalized = title.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                continue;
            }

            if (char.IsWhiteSpace(character) || character is '-' or '_')
            {
                builder.Append('-');
            }
        }

        var fileName = string.Join('-', builder
            .ToString()
            .Split('-', StringSplitOptions.RemoveEmptyEntries));

        return string.IsNullOrWhiteSpace(fileName) ? "sinav" : fileName;
    }

    private static DateTime ToUiDateTime(DateTime dateTime)
    {
        return DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
    }
}

public sealed record TeacherDashboardResponse(
    int TotalCourseCount,
    int TotalQuestionCount,
    int TotalExamCount,
    int PublishedExamCount);

public sealed record TeacherCourseResponse(
    Guid Id,
    string Name,
    string Code,
    string Description);

public sealed record TeacherErrorResponse(string Message);

public sealed record CreateTeacherQuestionRequest(
    Guid CourseId,
    QuestionDifficulty Difficulty,
    string Text,
    IReadOnlyList<CreateTeacherQuestionOptionRequest> Options);

public sealed record CreateTeacherQuestionOptionRequest(
    string Text,
    bool IsCorrect);

public sealed record TeacherQuestionResponse(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Text,
    string Difficulty,
    string DifficultyDisplayName,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<TeacherQuestionOptionResponse> Options);

public sealed record TeacherQuestionOptionResponse(
    Guid Id,
    string Text,
    bool IsCorrect);

public sealed record QuestionPoolSummaryResponse(
    int EasyCount,
    int MediumCount,
    int HardCount,
    int TotalCount);

public enum QuestionSourceDifficulty
{
    Easy = 1,
    Medium = 2,
    Hard = 3,
    Mixed = 4
}

public sealed record GenerateExamFromPoolRequest(
    Guid CourseId,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    QuestionSourceDifficulty QuestionSourceDifficulty,
    int QuestionCount);

public sealed record GenerateExamFromPoolResponse(
    Guid ExamId,
    string Title,
    int TotalQuestionCount,
    int EasyQuestionCount,
    int MediumQuestionCount,
    int HardQuestionCount,
    IReadOnlyList<GeneratedExamQuestionResponse> SelectedQuestions);

public sealed record GeneratedExamQuestionResponse(
    Guid QuestionId,
    string Text,
    string Difficulty,
    string DifficultyDisplayName,
    int OrderNo);

public sealed record TeacherExamListResponse(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Title,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    bool IsPublished,
    int QuestionCount);

public sealed record TeacherExamDetailResponse(
    Guid Id,
    Guid CourseId,
    string CourseName,
    string CourseCode,
    string Title,
    string Description,
    DateTime StartDate,
    DateTime EndDate,
    int DurationMinutes,
    bool IsPublished,
    int EasyQuestionCount,
    int MediumQuestionCount,
    int HardQuestionCount,
    int TotalQuestionCount,
    IReadOnlyList<GeneratedExamQuestionResponse> Questions);

public sealed record TeacherResultResponse(
    Guid StudentExamId,
    Guid ExamId,
    string ExamTitle,
    string CourseName,
    string StudentFullName,
    string StudentEmail,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt);

public sealed record TeacherResultDetailResponse(
    Guid StudentExamId,
    string ExamTitle,
    string CourseName,
    string StudentFullName,
    string StudentEmail,
    int TotalQuestionCount,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal Score,
    DateTime SubmittedAt,
    IReadOnlyList<TeacherResultQuestionResponse> Questions);

public sealed record TeacherResultQuestionResponse(
    string QuestionText,
    string? SelectedOptionText,
    string CorrectOptionText,
    bool IsCorrect,
    bool IsBlank);

internal sealed record QuestionSelectionResult(
    IReadOnlyList<Question> Questions,
    string? ErrorMessage);
