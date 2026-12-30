using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class UserSectionAssignmentConfiguration : IEntityTypeConfiguration<UserSectionAssignment>
{
    public void Configure(EntityTypeBuilder<UserSectionAssignment> builder)
    {
        builder.ToTable("user_section_assignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(assignment => assignment.IdentitySubject)
            .HasMaxLength(UserSectionAssignment.IdentitySubjectMaxLength)
            .IsRequired();
        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(assignment => assignment.SectionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(assignment => new { assignment.IdentitySubject, assignment.SectionId }).IsUnique();
    }
}
