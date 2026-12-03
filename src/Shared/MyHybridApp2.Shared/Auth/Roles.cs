namespace MyHybridApp2.Shared.Auth;

/// <summary>
/// Roles a user can be assigned within a school. Business code checks permissions, not role names.
/// The role-to-permission map belongs to the identity module.
/// </summary>
public static class Roles
{
    public const string Principal = "Principal";
    public const string Teacher = "Teacher";
    public const string Parent = "Parent";

    public static IReadOnlyList<string> All { get; } = [Principal, Teacher, Parent];

    public static bool IsKnown(string role) => All.Contains(role, StringComparer.Ordinal);
}
