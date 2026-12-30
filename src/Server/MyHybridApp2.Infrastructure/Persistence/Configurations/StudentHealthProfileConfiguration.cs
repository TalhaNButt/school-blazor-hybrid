using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentHealthProfileConfiguration : IEntityTypeConfiguration<StudentHealthProfile>
{
    public void Configure(EntityTypeBuilder<StudentHealthProfile> builder)
    {
        builder.ToTable("student_health_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(profile => profile.BloodType).HasMaxLength(StudentHealthProfile.BloodTypeMaxLength);
        builder.Property(profile => profile.Allergies).HasMaxLength(StudentHealthProfile.GeneralInformationMaxLength);
        builder.Property(profile => profile.MedicalConditions).HasMaxLength(StudentHealthProfile.GeneralInformationMaxLength);
        builder.Property(profile => profile.Medications).HasMaxLength(StudentHealthProfile.GeneralInformationMaxLength);
        builder.Property(profile => profile.PhysicianName).HasMaxLength(StudentHealthProfile.ProviderNameMaxLength);
        builder.Property(profile => profile.PhysicianPhoneNumber).HasMaxLength(StudentHealthProfile.ProviderPhoneMaxLength);
        builder.Property(profile => profile.Notes).HasMaxLength(StudentHealthProfile.GeneralInformationMaxLength);
        builder.HasOne<Student>()
            .WithOne(student => student.HealthProfile)
            .HasForeignKey<StudentHealthProfile>(profile => profile.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(profile => profile.StudentId).IsUnique();
    }
}
