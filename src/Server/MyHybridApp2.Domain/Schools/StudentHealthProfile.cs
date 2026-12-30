using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class StudentHealthProfile : Entity
{
    public const int BloodTypeMaxLength = 20;
    public const int GeneralInformationMaxLength = 2000;
    public const int ProviderNameMaxLength = 200;
    public const int ProviderPhoneMaxLength = 50;

    private StudentHealthProfile() { }

    public Guid StudentId { get; private set; }
    public string? BloodType { get; private set; }
    public string? Allergies { get; private set; }
    public string? MedicalConditions { get; private set; }
    public string? Medications { get; private set; }
    public string? PhysicianName { get; private set; }
    public string? PhysicianPhoneNumber { get; private set; }
    public string? Notes { get; private set; }

    public static StudentHealthProfile Create(
        Guid studentId,
        string? bloodType = null,
        string? allergies = null,
        string? medicalConditions = null,
        string? medications = null,
        string? physicianName = null,
        string? physicianPhoneNumber = null,
        string? notes = null)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        return new StudentHealthProfile
        {
            StudentId = studentId,
            BloodType = bloodType,
            Allergies = allergies,
            MedicalConditions = medicalConditions,
            Medications = medications,
            PhysicianName = physicianName,
            PhysicianPhoneNumber = physicianPhoneNumber,
            Notes = notes
        };
    }
}
