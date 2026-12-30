namespace MyHybridApp2.Contracts.Schools;

/// <summary>Represents a child associated with the signed-in parent.</summary>
public sealed record ParentChildResponse(Guid Id, string Name);

/// <summary>Represents a child's profile and saved family, health, school card, and payment details.</summary>
public sealed record ParentChildProfileResponse(
    Guid Id,
    string Name,
    string StudentNumber,
    string SchoolName,
    string SectionName,
    IReadOnlyList<ChildParentResponse> Parents,
    IReadOnlyList<ChildContactResponse> Contacts,
    ChildHealthProfileResponse? HealthProfile,
    IReadOnlyList<ChildImmunizationResponse> Immunizations,
    ChildSchoolCardResponse? SchoolCard,
    IReadOnlyList<ChildPaymentResponse> Payments);

/// <summary>Represents a parent linked to a child through a parent-student assignment.</summary>
public sealed record ChildParentResponse(
    Guid AssignmentId,
    string? Name,
    string? PhoneNumber,
    string? Email);

/// <summary>Represents the signed-in parent's profile details.</summary>
public sealed record ParentProfileResponse(string Name, string? PhoneNumber, string? Email);

/// <summary>Request to update the signed-in parent's contact details.</summary>
public sealed record UpdateParentProfileRequest(string? PhoneNumber, string? Email);

/// <summary>Represents a parent, guardian, or emergency contact for a child.</summary>
public sealed record ChildContactResponse(
    Guid Id,
    string Type,
    string Name,
    string? Relationship,
    string? PhoneNumber,
    string? Email,
    bool IsPrimary);

/// <summary>Represents saved health information for a child.</summary>
public sealed record ChildHealthProfileResponse(
    string? BloodType,
    string? Allergies,
    string? MedicalConditions,
    string? Medications,
    string? PhysicianName,
    string? PhysicianPhoneNumber,
    string? Notes);

/// <summary>Represents an immunization recorded for a child.</summary>
public sealed record ChildImmunizationResponse(
    Guid Id,
    string VaccineName,
    DateOnly AdministeredOn,
    string? Dose,
    string? ProviderName,
    string? Notes);

/// <summary>Represents the current school card record for a child.</summary>
public sealed record ChildSchoolCardResponse(
    bool IsIssued,
    string? CardNumber,
    DateOnly? IssuedOn,
    DateOnly? ExpiresOn,
    bool HasDocument);

/// <summary>Represents a school fee payment record for a child.</summary>
public sealed record ChildPaymentResponse(
    Guid Id,
    DateOnly PaidOn,
    string Description,
    string ReceiptNumber,
    decimal Amount,
    string CurrencyCode,
    string AcademicYear,
    string Status);
