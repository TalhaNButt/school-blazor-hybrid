using System.Reflection;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Domain.Common;
using MyHybridApp2.Infrastructure.Persistence;

namespace MyHybridApp2.Api.IntegrationTests;

/// <summary>
/// Keeps business code independent of the identity provider, so the identity module can be replaced.
/// </summary>
public sealed class ModuleBoundaryTests
{
    public static TheoryData<string> BusinessAssemblies => new()
    {
        typeof(Entity).Assembly.GetName().Name!,
        typeof(IAppDbContext).Assembly.GetName().Name!,
        typeof(AppDbContext).Assembly.GetName().Name!
    };

    [Theory]
    [MemberData(nameof(BusinessAssemblies))]
    public void BusinessAssemblies_DoNotReferenceTheIdentityModuleOrProvider(string assemblyName)
    {
        var references = Assembly.Load(assemblyName).GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty);

        Assert.DoesNotContain(references, name =>
            name == "MyHybridApp2.Identity" ||
            name.StartsWith("Microsoft.AspNetCore.Identity", StringComparison.Ordinal) ||
            name.StartsWith("Microsoft.AspNetCore.Authentication", StringComparison.Ordinal));
    }
}
