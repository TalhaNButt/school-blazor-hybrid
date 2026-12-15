using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.Schools;

public sealed class School : Entity
{
    public const int CodeMaxLength = 100;
    public const int NameMaxLength = 200;
    public const int ImageUrlMaxLength = 2048;

    private School() { }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string ImageUrl { get; private set; } = string.Empty;

    public static School Create(string code, string name, string imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);

        return new School { Code = code, Name = name, ImageUrl = imageUrl };
    }
}
