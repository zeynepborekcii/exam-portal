using EduExamPortal.Domain.Questions;

namespace EduExamPortal.Domain.StudentExams;

public class StudentAnswer
{
    public Guid Id { get; set; }
    public Guid StudentExamId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid SelectedOptionId { get; set; }
    public DateTime AnsweredAt { get; set; }

    public StudentExam StudentExam { get; set; } = null!;
    public Question Question { get; set; } = null!;
    public QuestionOption SelectedOption { get; set; } = null!;
}
