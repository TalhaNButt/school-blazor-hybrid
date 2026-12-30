namespace MyHybridApp2.Contracts.TeacherProfiles;

/// <summary>Read-only teacher details returned for the authenticated teacher.</summary>
public sealed record TeacherProfileResponse(
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Gender,
    string? BloodGroup,
    DateOnly? DateOfBirth,
    string? ContactNumber,
    string? Email,
    string? AcademicInstitute,
    string? AcademicDegree,
    string? Experience);
