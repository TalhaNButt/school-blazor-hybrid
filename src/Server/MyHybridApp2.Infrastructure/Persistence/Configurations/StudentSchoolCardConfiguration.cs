using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentSchoolCardConfiguration : IEntityTypeConfiguration<StudentSchoolCard>
{
    public void Configure(EntityTypeBuilder<StudentSchoolCard> builder)
    {
        builder.ToTable("student_school_cards");
        builder.HasKey(card => card.Id);
        builder.Property(card => card.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(card => card.IsIssued).IsRequired();
        builder.Property(card => card.CardNumber).HasMaxLength(StudentSchoolCard.CardNumberMaxLength);
        builder.Property(card => card.IssuedOn);
        builder.Property(card => card.ExpiresOn);
        builder.Property(card => card.DocumentStorageKey).HasMaxLength(StudentSchoolCard.DocumentStorageKeyMaxLength);
        builder.HasOne<Student>()
            .WithOne(student => student.SchoolCard)
            .HasForeignKey<StudentSchoolCard>(card => card.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(card => card.StudentId).IsUnique();
    }
}
