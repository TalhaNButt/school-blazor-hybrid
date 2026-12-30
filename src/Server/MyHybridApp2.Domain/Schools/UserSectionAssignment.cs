using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class UserSectionAssignment : Entity
{
    public const int IdentitySubjectMaxLength = 200;

    private UserSectionAssignment() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public Guid SectionId { get; private set; }

    public static UserSectionAssignment Create(string identitySubject, Guid sectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        if (sectionId == Guid.Empty)
        {
            throw new ArgumentException("A section is required.", nameof(sectionId));
        }

        return new UserSectionAssignment { IdentitySubject = identitySubject, SectionId = sectionId };
    }
}
