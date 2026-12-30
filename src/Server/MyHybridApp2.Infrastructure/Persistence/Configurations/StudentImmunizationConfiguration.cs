using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentImmunizationConfiguration : IEntityTypeConfiguration<StudentImmunization>
{
    public void Configure(EntityTypeBuilder<StudentImmunization> builder)
    {
        builder.ToTable("student_immunizations");
        builder.HasKey(immunization => immunization.Id);
        builder.Property(immunization => immunization.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(immunization => immunization.VaccineName)
            .HasMaxLength(StudentImmunization.VaccineNameMaxLength)
            .IsRequired();
        builder.Property(immunization => immunization.AdministeredOn).IsRequired();
        builder.Property(immunization => immunization.Dose).HasMaxLength(StudentImmunization.DoseMaxLength);
        builder.Property(immunization => immunization.ProviderName)
            .HasMaxLength(StudentImmunization.ProviderNameMaxLength);
        builder.Property(immunization => immunization.Notes).HasMaxLength(StudentImmunization.NotesMaxLength);
        builder.HasOne<Student>()
            .WithMany(student => student.Immunizations)
            .HasForeignKey(immunization => immunization.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(immunization => new { immunization.StudentId, immunization.AdministeredOn });
    }
}
