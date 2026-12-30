using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class StudentSchoolCard : Entity
{
    public const int CardNumberMaxLength = 100;
    public const int DocumentStorageKeyMaxLength = 200;

    private StudentSchoolCard() { }

    public Guid StudentId { get; private set; }
    public bool IsIssued { get; private set; }
    public string? CardNumber { get; private set; }
    public DateOnly? IssuedOn { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }
    public string? DocumentStorageKey { get; private set; }

    public static StudentSchoolCard Create(
        Guid studentId,
        bool isIssued,
        string? cardNumber = null,
        DateOnly? issuedOn = null,
        DateOnly? expiresOn = null,
        string? documentStorageKey = null)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        if (!isIssued && (issuedOn is not null || expiresOn is not null || documentStorageKey is not null))
        {
            throw new ArgumentException("An unissued school card cannot have issue, expiry, or document details.");
        }

        return new StudentSchoolCard
        {
            StudentId = studentId,
            IsIssued = isIssued,
            CardNumber = cardNumber,
            IssuedOn = issuedOn,
            ExpiresOn = expiresOn,
            DocumentStorageKey = documentStorageKey
        };
    }
}
