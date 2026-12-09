using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.TeacherProfiles;

public sealed class TeacherProfile : Entity
{
    public const int IdentitySubjectMaxLength = 200;

    private TeacherProfile() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = string.Empty;
    public string? Gender { get; private set; }
    public string? BloodGroup { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? ContactNumber { get; private set; }
    public string? Email { get; private set; }
    public string? AcademicInstitute { get; private set; }
    public string? AcademicDegree { get; private set; }
    public string? Experience { get; private set; }

    public static TeacherProfile Create(
        string identitySubject,
        string firstName,
        string lastName,
        string? middleName = null,
        string? gender = null,
        string? bloodGroup = null,
        DateOnly? dateOfBirth = null,
        string? contactNumber = null,
        string? email = null,
        string? academicInstitute = null,
        string? academicDegree = null,
        string? experience = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        return new TeacherProfile
        {
            IdentitySubject = identitySubject,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Gender = gender,
            BloodGroup = bloodGroup,
            DateOfBirth = dateOfBirth,
            ContactNumber = contactNumber,
            Email = email,
            AcademicInstitute = academicInstitute,
            AcademicDegree = academicDegree,
            Experience = experience
        };
    }
}
