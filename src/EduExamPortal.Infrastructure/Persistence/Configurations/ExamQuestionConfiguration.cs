using EduExamPortal.Domain.Exams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduExamPortal.Infrastructure.Persistence.Configurations;

public sealed class ExamQuestionConfiguration : IEntityTypeConfiguration<ExamQuestion>
{
    public void Configure(EntityTypeBuilder<ExamQuestion> builder)
    {
        builder.ToTable("ExamQuestions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrderNo)
            .IsRequired();

        builder.HasIndex(x => new { x.ExamId, x.QuestionId })
            .IsUnique();

        builder.HasIndex(x => new { x.ExamId, x.OrderNo })
            .IsUnique();

        builder.HasOne(x => x.Exam)
            .WithMany(x => x.ExamQuestions)
            .HasForeignKey(x => x.ExamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Question)
            .WithMany()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
