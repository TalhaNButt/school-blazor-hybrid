namespace MyHybridApp2.Contracts.Schools;

public sealed record SchoolSelectionResponse(string Id, string Name, string ImageUrl);

public sealed record SectionSelectionResponse(string Id, string Name, string ImageUrl);

public sealed record SchoolSectionsResponse(
    string SchoolId,
    string SchoolName,
    IReadOnlyList<SectionSelectionResponse> Sections);
