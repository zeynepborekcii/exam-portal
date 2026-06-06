using EduExamPortal.Domain.Exams;
using EduExamPortal.Domain.Users;

namespace EduExamPortal.Domain.StudentExams;

public class StudentExam
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid ExamId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public StudentExamStatus Status { get; set; }
    public int TotalQuestionCount { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public decimal Score { get; set; }
    public DateTime CreatedAt { get; set; }

    public AppUser Student { get; set; } = null!;
    public Exam Exam { get; set; } = null!;
    public ICollection<StudentAnswer> Answers { get; set; } = [];
}
