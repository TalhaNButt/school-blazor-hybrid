using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public enum StudentPaymentStatus
{
    Paid,
    Pending,
    Failed,
    Refunded
}

public sealed class StudentPayment : Entity
{
    public const int DescriptionMaxLength = 300;
    public const int ReceiptNumberMaxLength = 100;
    public const int CurrencyCodeLength = 3;
    public const int AcademicYearMaxLength = 20;

    private StudentPayment() { }

    public Guid StudentId { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string ReceiptNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string AcademicYear { get; private set; } = string.Empty;
    public StudentPaymentStatus Status { get; private set; }

    public static StudentPayment Create(
        Guid studentId,
        DateOnly paidOn,
        string description,
        string receiptNumber,
        decimal amount,
        string currencyCode,
        string academicYear,
        StudentPaymentStatus status)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(receiptNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(academicYear);
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        return new StudentPayment
        {
            StudentId = studentId,
            PaidOn = paidOn,
            Description = description,
            ReceiptNumber = receiptNumber,
            Amount = amount,
            CurrencyCode = currencyCode,
            AcademicYear = academicYear,
            Status = status
        };
    }
}
