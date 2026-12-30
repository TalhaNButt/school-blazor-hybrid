using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class UserSchoolAssignment : Entity
{
    public const int IdentitySubjectMaxLength = 200;

    private UserSchoolAssignment() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public Guid SchoolId { get; private set; }

    public static UserSchoolAssignment Create(string identitySubject, Guid schoolId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        if (schoolId == Guid.Empty)
        {
            throw new ArgumentException("A school is required.", nameof(schoolId));
        }

        return new UserSchoolAssignment { IdentitySubject = identitySubject, SchoolId = schoolId };
    }
}
