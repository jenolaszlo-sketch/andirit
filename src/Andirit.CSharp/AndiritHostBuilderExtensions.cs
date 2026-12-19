using Microsoft.Extensions.DependencyInjection;
using Andirit;

namespace Andirit.CSharp;

/// <summary>C#-specific extensions for <see cref="AndiritHostBuilder"/>.</summary>
public static class AndiritHostBuilderExtensions
{
    /// <summary>Adds the Roslyn-based C# extraction plugin with default NuGet resolver.</summary>
    public static AndiritHostBuilder AddCSharpPlugin(this AndiritHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddPlugin(new CSharpCodeGraphPlugin());
    }
}
