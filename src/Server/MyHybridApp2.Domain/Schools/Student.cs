using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class Student : Entity
{
    public const int NameMaxLength = 200;
    public const int StudentNumberMaxLength = 100;
    public const int AvatarStorageKeyMaxLength = 100;

    private Student() { }

    public Guid SectionId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string StudentNumber { get; private set; } = string.Empty;
    public string? AvatarStorageKey { get; private set; }
    public ICollection<StudentContact> Contacts { get; } = new List<StudentContact>();
    public StudentHealthProfile? HealthProfile { get; private set; }
    public ICollection<StudentImmunization> Immunizations { get; } = new List<StudentImmunization>();
    public StudentSchoolCard? SchoolCard { get; private set; }
    public ICollection<StudentPayment> Payments { get; } = new List<StudentPayment>();

    public static Student Create(Guid sectionId, string name, string studentNumber)
    {
        if (sectionId == Guid.Empty)
        {
            throw new ArgumentException("A section is required.", nameof(sectionId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentNumber);

        return new Student
        {
            SectionId = sectionId,
            Name = name,
            StudentNumber = studentNumber
        };
    }

    public void SetAvatarStorageKey(string storageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        if (storageKey.Length > AvatarStorageKeyMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(storageKey));
        }

        AvatarStorageKey = storageKey;
    }
}
