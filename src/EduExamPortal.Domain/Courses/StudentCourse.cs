using EduExamPortal.Domain.Users;

namespace EduExamPortal.Domain.Courses;

public class StudentCourse
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public DateTime CreatedAt { get; set; }

    public AppUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
