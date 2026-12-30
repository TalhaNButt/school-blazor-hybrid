using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class StudentPaymentConfiguration : IEntityTypeConfiguration<StudentPayment>
{
    public void Configure(EntityTypeBuilder<StudentPayment> builder)
    {
        builder.ToTable("student_payments");
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(payment => payment.PaidOn).IsRequired();
        builder.Property(payment => payment.Description)
            .HasMaxLength(StudentPayment.DescriptionMaxLength)
            .IsRequired();
        builder.Property(payment => payment.ReceiptNumber)
            .HasMaxLength(StudentPayment.ReceiptNumberMaxLength)
            .IsRequired();
        builder.Property(payment => payment.Amount).HasPrecision(12, 2).IsRequired();
        builder.Property(payment => payment.CurrencyCode)
            .HasMaxLength(StudentPayment.CurrencyCodeLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(payment => payment.AcademicYear)
            .HasMaxLength(StudentPayment.AcademicYearMaxLength)
            .IsRequired();
        builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Student>()
            .WithMany(student => student.Payments)
            .HasForeignKey(payment => payment.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(payment => new { payment.StudentId, payment.PaidOn });
        builder.HasIndex(payment => new { payment.StudentId, payment.ReceiptNumber }).IsUnique();
    }
}
