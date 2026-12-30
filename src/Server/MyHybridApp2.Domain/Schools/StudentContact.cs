using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public enum StudentContactType
{
    Parent,
    Guardian,
    Emergency
}

public sealed class StudentContact : Entity
{
    public const int NameMaxLength = 200;
    public const int RelationshipMaxLength = 100;
    public const int PhoneNumberMaxLength = 50;
    public const int EmailMaxLength = 320;

    private StudentContact() { }

    public Guid StudentId { get; private set; }
    public StudentContactType Type { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Relationship { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public bool IsPrimary { get; private set; }

    public static StudentContact Create(
        Guid studentId,
        StudentContactType type,
        string name,
        string? relationship = null,
        string? phoneNumber = null,
        string? email = null,
        bool isPrimary = false)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new StudentContact
        {
            StudentId = studentId,
            Type = type,
            Name = name,
            Relationship = relationship,
            PhoneNumber = phoneNumber,
            Email = email,
            IsPrimary = isPrimary
        };
    }
}
