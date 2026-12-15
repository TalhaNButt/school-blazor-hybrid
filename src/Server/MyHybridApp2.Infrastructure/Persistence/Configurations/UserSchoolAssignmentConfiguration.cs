using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class UserSchoolAssignmentConfiguration : IEntityTypeConfiguration<UserSchoolAssignment>
{
    public void Configure(EntityTypeBuilder<UserSchoolAssignment> builder)
    {
        builder.ToTable("user_school_assignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(assignment => assignment.IdentitySubject)
            .HasMaxLength(UserSchoolAssignment.IdentitySubjectMaxLength)
            .IsRequired();
        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(assignment => assignment.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(assignment => new { assignment.IdentitySubject, assignment.SchoolId }).IsUnique();
    }
}
