using System.Reflection;
using Starter.Application.Suppliers;
using Starter.Domain.Suppliers;
using Starter.Infrastructure.Persistence;

namespace Starter.UnitTests;

/// <summary>Dependencies point inward: Api -> Application -> Domain, Infrastructure -> Application.</summary>
public class LayerTests
{
    private static readonly string[] Framework = ["System", "netstandard", "mscorlib"];

    [Fact]
    public void Domain_ReferencesOnlyTheBaseLibrary() =>
        Assert.Empty(ReferencesOf(typeof(Supplier), except: Framework));

    [Fact]
    public void Application_ReferencesOnlyTheDomainAndTheContainerAbstractions() =>
        Assert.Empty(ReferencesOf(
            typeof(CreateSupplier),
            except: [.. Framework, "Starter.Domain", "Microsoft.Extensions.DependencyInjection.Abstractions"]));

    [Fact]
    public void Infrastructure_DoesNotReferenceTheApi() =>
        Assert.DoesNotContain("Starter.Api", ReferencesOf(typeof(AppDbContext), except: []));

    private static IEnumerable<string> ReferencesOf(Type type, string[] except) =>
        type.Assembly.GetReferencedAssemblies()
            .Select((AssemblyName reference) => reference.Name!)
            .Where(name => !except.Any(allowed =>
                name == allowed || (Framework.Contains(allowed) && name.StartsWith(allowed + ".", StringComparison.Ordinal))));
}
