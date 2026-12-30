using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class StudentImmunization : Entity
{
    public const int VaccineNameMaxLength = 200;
    public const int DoseMaxLength = 100;
    public const int ProviderNameMaxLength = 200;
    public const int NotesMaxLength = 1000;

    private StudentImmunization() { }

    public Guid StudentId { get; private set; }
    public string VaccineName { get; private set; } = string.Empty;
    public DateOnly AdministeredOn { get; private set; }
    public string? Dose { get; private set; }
    public string? ProviderName { get; private set; }
    public string? Notes { get; private set; }

    public static StudentImmunization Create(
        Guid studentId,
        string vaccineName,
        DateOnly administeredOn,
        string? dose = null,
        string? providerName = null,
        string? notes = null)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student is required.", nameof(studentId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(vaccineName);

        return new StudentImmunization
        {
            StudentId = studentId,
            VaccineName = vaccineName,
            AdministeredOn = administeredOn,
            Dose = dose,
            ProviderName = providerName,
            Notes = notes
        };
    }
}
