using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("students");
        builder.HasKey(student => student.Id);
        builder.Property(student => student.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(student => student.Name).HasMaxLength(Student.NameMaxLength).IsRequired();
        builder.Property(student => student.StudentNumber)
            .HasMaxLength(Student.StudentNumberMaxLength)
            .IsRequired();
        builder.Property(student => student.AvatarStorageKey)
            .HasMaxLength(Student.AvatarStorageKeyMaxLength);
        builder.HasOne<Section>()
            .WithMany()
            .HasForeignKey(student => student.SectionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(student => new { student.SectionId, student.StudentNumber }).IsUnique();
    }
}
