using EduExamPortal.Domain.Courses;
using EduExamPortal.Domain.Users;

namespace EduExamPortal.Domain.Exams;

public class Exam
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid TeacherId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAt { get; set; }

    public Course Course { get; set; } = null!;
    public AppUser Teacher { get; set; } = null!;
    public ICollection<ExamQuestion> ExamQuestions { get; set; } = [];
}
