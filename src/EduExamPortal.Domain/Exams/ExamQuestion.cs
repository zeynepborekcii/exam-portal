using EduExamPortal.Domain.Questions;

namespace EduExamPortal.Domain.Exams;

public class ExamQuestion
{
    public Guid Id { get; set; }
    public Guid ExamId { get; set; }
    public Guid QuestionId { get; set; }
    public int OrderNo { get; set; }

    public Exam Exam { get; set; } = null!;
    public Question Question { get; set; } = null!;
}
