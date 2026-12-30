using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentContactConfiguration : IEntityTypeConfiguration<StudentContact>
{
    public void Configure(EntityTypeBuilder<StudentContact> builder)
    {
        builder.ToTable("student_contacts");
        builder.HasKey(contact => contact.Id);
        builder.Property(contact => contact.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(contact => contact.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(contact => contact.Name).HasMaxLength(StudentContact.NameMaxLength).IsRequired();
        builder.Property(contact => contact.Relationship).HasMaxLength(StudentContact.RelationshipMaxLength);
        builder.Property(contact => contact.PhoneNumber).HasMaxLength(StudentContact.PhoneNumberMaxLength);
        builder.Property(contact => contact.Email).HasMaxLength(StudentContact.EmailMaxLength);
        builder.HasOne<Student>()
            .WithMany(student => student.Contacts)
            .HasForeignKey(contact => contact.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(contact => new { contact.StudentId, contact.Type, contact.IsPrimary });
    }
}
