using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class ParentProfile : Entity
{
    public const int IdentitySubjectMaxLength = 200;
    public const int NameMaxLength = 200;
    public const int PhoneNumberMaxLength = 50;
    public const int EmailMaxLength = 320;

    private ParentProfile() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }

    public static ParentProfile Create(
        string identitySubject,
        string name,
        string? phoneNumber,
        string? email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        ValidateName(name);

        return new ParentProfile
        {
            IdentitySubject = identitySubject,
            Name = name,
            PhoneNumber = phoneNumber,
            Email = email
        };
    }

    public void UpdateName(string name)
    {
        ValidateName(name);
        Name = name;
    }

    public void UpdateContactDetails(string? phoneNumber, string? email)
    {
        PhoneNumber = phoneNumber;
        Email = email;
    }

    private static void ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > NameMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(name));
        }
    }
}
