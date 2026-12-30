using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class ParentStudentAssignment : Entity
{
    public const int IdentitySubjectMaxLength = 200;

    private ParentStudentAssignment() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public Guid StudentId { get; private set; }

    public static ParentStudentAssignment Create(string identitySubject, Guid studentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        return new ParentStudentAssignment { IdentitySubject = identitySubject, StudentId = studentId };
    }
}
