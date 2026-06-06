using EduExamPortal.Domain.Users;

namespace EduExamPortal.Domain.Courses;

public class TeacherCourse
{
    public Guid Id { get; set; }
    public Guid TeacherId { get; set; }
    public Guid CourseId { get; set; }
    public DateTime CreatedAt { get; set; }

    public AppUser Teacher { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
