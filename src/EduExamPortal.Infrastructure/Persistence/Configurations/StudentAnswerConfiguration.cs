using EduExamPortal.Domain.StudentExams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduExamPortal.Infrastructure.Persistence.Configurations;

public sealed class StudentAnswerConfiguration : IEntityTypeConfiguration<StudentAnswer>
{
    public void Configure(EntityTypeBuilder<StudentAnswer> builder)
    {
        builder.ToTable("StudentAnswers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AnsweredAt)
            .IsRequired();

        builder.HasIndex(x => new { x.StudentExamId, x.QuestionId })
            .IsUnique();

        builder.HasOne(x => x.StudentExam)
            .WithMany(x => x.Answers)
            .HasForeignKey(x => x.StudentExamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Question)
            .WithMany()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SelectedOption)
            .WithMany()
            .HasForeignKey(x => x.SelectedOptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
