using EduExamPortal.Domain.Courses;
using EduExamPortal.Domain.Users;

namespace EduExamPortal.Domain.Questions;

public class Question
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid TeacherId { get; set; }
    public string Text { get; set; } = string.Empty;
    public QuestionDifficulty Difficulty { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public Course Course { get; set; } = null!;
    public AppUser Teacher { get; set; } = null!;
    public ICollection<QuestionOption> Options { get; set; } = [];
}
