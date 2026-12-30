using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class ParentStudentAssignmentConfiguration : IEntityTypeConfiguration<ParentStudentAssignment>
{
    public void Configure(EntityTypeBuilder<ParentStudentAssignment> builder)
    {
        builder.ToTable("parent_student_assignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(assignment => assignment.IdentitySubject)
            .HasMaxLength(ParentStudentAssignment.IdentitySubjectMaxLength)
            .IsRequired();
        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(assignment => assignment.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(assignment => new { assignment.IdentitySubject, assignment.StudentId }).IsUnique();
        builder.HasIndex(assignment => new { assignment.StudentId, assignment.IdentitySubject });
    }
}
