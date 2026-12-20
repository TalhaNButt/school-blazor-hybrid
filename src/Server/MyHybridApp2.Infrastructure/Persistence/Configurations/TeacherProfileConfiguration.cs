using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.TeacherProfiles;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class TeacherProfileConfiguration : IEntityTypeConfiguration<TeacherProfile>
{
    public void Configure(EntityTypeBuilder<TeacherProfile> builder)
    {
        builder.ToTable("teacher_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(profile => profile.IdentitySubject)
            .HasMaxLength(TeacherProfile.IdentitySubjectMaxLength)
            .IsRequired();
        builder.Property(profile => profile.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(profile => profile.MiddleName).HasMaxLength(100);
        builder.Property(profile => profile.LastName).HasMaxLength(100).IsRequired();
        builder.Property(profile => profile.Gender).HasMaxLength(30);
        builder.Property(profile => profile.BloodGroup).HasMaxLength(20);
        builder.Property(profile => profile.DateOfBirth).HasColumnType("date");
        builder.Property(profile => profile.ContactNumber).HasMaxLength(40);
        builder.Property(profile => profile.Email).HasMaxLength(320);
        builder.Property(profile => profile.AcademicInstitute).HasMaxLength(200);
        builder.Property(profile => profile.AcademicDegree).HasMaxLength(120);
        builder.Property(profile => profile.Experience).HasMaxLength(100);
        builder.HasIndex(profile => profile.IdentitySubject).IsUnique();
    }
}
