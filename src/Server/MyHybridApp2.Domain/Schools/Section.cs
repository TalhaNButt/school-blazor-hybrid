using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class Section : Entity
{
    public const int CodeMaxLength = 100;
    public const int NameMaxLength = 200;
    public const int ImageUrlMaxLength = 2048;

    private Section() { }

    public Guid SchoolId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string ImageUrl { get; private set; } = string.Empty;

    public static Section Create(Guid schoolId, string code, string name, string imageUrl)
    {
        if (schoolId == Guid.Empty)
        {
            throw new ArgumentException("A school is required.", nameof(schoolId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);

        return new Section
        {
            SchoolId = schoolId,
            Code = code,
            Name = name,
            ImageUrl = imageUrl
        };
    }
}
