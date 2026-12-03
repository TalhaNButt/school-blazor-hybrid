using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Identity.Authorization;
using MyHybridApp2.Identity.Users;

namespace MyHybridApp2.Identity.Persistence.Configurations;

internal sealed class RoleAssignmentConfiguration : IEntityTypeConfiguration<RoleAssignment>
{
    public void Configure(EntityTypeBuilder<RoleAssignment> builder)
    {
        builder.ToTable("role_assignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Role).HasMaxLength(RoleAssignment.RoleMaxLength).IsRequired();
        builder.Property(assignment => assignment.SchoolId).HasMaxLength(RoleAssignment.SchoolIdMaxLength).IsRequired();
        builder.Property(assignment => assignment.SectionId).HasMaxLength(RoleAssignment.SectionIdMaxLength);
        builder.Ignore(assignment => assignment.IsActive);

        builder.HasOne<AuthUser>()
            .WithMany()
            .HasForeignKey(assignment => assignment.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // One active assignment per user, role, school and section. NULL sections count as equal, so a principal
        // cannot hold the same school twice. Revoked rows are kept and don't block re-granting.
        builder.HasIndex(assignment => new { assignment.UserId, assignment.Role, assignment.SchoolId, assignment.SectionId })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(assignment => new { assignment.SchoolId, assignment.Role });

        builder.HasQueryFilter(assignment => assignment.DeletedAt == null);
    }
}
