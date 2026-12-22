namespace MyHybridApp2.Contracts.Schools;

public sealed record ParentChildResponse(Guid Id, string Name);

public sealed record ParentChildProfileResponse(
    Guid Id,
    string Name,
    string StudentNumber,
    string SchoolName,
    string SectionName);
