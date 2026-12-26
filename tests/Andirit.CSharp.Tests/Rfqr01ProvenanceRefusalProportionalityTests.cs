using System.Security.Cryptography;
using System.Text;

namespace Andirit.CSharp.Tests;

/// <summary>
/// RFQR-01 / OPS-01 regression witnesses: the verified-provenance evaluation
/// refusal must be proportionate to the MSBuild inputs the C# discovery
/// actually consumes. Benign MSBuild metadata (a $(NoWarn) property append, a
/// conditional AssemblyMetadata item, a None item carrying a package path) must
/// not refuse a project; an unevaluated construct that can change an analyzed
/// input (Compile, ProjectReference, PackageReference, DefineConstants, ...)
/// or an Import/Reference element must still refuse (DEF-H03-E fail-closed).
/// </summary>
public sealed class Rfqr01ProvenanceRefusalProportionalityTests
{
    private static CodeGraphSource Source(string path, string content) => new(path,
        "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))),
        _ => new ValueTask<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(content))));

    private static CodeGraphPluginContext Context(IEnumerable<(string Path, string Text)> sources) =>
        new(new("repo:rfqr01"), "memory://fixture", new("run:rfqr01"),
            sources.Select(s => Source(s.Path, s.Text)).ToArray());

    private static ValueTask<VerifiedCSharpAnalysis> Prepare(params (string Path, string Text)[] sources) =>
        CSharpCodeGraphPlugin.PrepareAnalysisAsync(Context(sources));

    private static CodeGraphPluginContext ContextAt(string location, IEnumerable<(string Path, string Text)> sources) =>
        new(new("repo:rfqr01"), location, new("run:rfqr01"),
            sources.Select(s => Source(s.Path, s.Text)).ToArray());

    [Fact]
    public async Task ReferenceEscapingAndReenteringScopedRootResolvesFromRepositoryLocation()
    {
        var root = Path.Combine(Path.GetTempPath(), "andirit-rfqr01-scope-" + Guid.NewGuid().ToString("N")[..8]);
        var location = Path.Combine(root, "src");
        Directory.CreateDirectory(location);
        try
        {
            // The App project references the sibling project by a path written
            // from the *true* repository root: it leaves the scoped root
            // (src) and re-enters it. Resolving against the real repository
            // location finds Lib; the pure relative combiner clamped ".." and
            // produced the nonexistent "src/Lib/Lib.csproj".
            var analysis = await CSharpCodeGraphPlugin.PrepareAnalysisAsync(ContextAt(location, new (string, string)[]
            {
                ("Lib/Lib.csproj", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>"),
                ("Lib/Lib.cs", "namespace Lib; public static class Helper { public static int Answer() => 42; }"),
                ("App/App.csproj", "<Project><ItemGroup><ProjectReference Include=\"..\\..\\src\\Lib\\Lib.csproj\" /></ItemGroup></Project>"),
                ("App/App.cs", "public class App { public int Read() => Lib.Helper.Answer(); }"),
            }));

            Assert.True(analysis.Universe.IsComplete, string.Join(";", analysis.Universe.Refusals));
            Assert.All(analysis.Projects, project => Assert.NotNull(project.Verified));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task ReferenceOutsideScopedRepositoryStillRefuses()
    {
        var root = Path.Combine(Path.GetTempPath(), "andirit-rfqr01-scope-" + Guid.NewGuid().ToString("N")[..8]);
        var location = Path.Combine(root, "src");
        Directory.CreateDirectory(location);
        try
        {
            var analysis = await CSharpCodeGraphPlugin.PrepareAnalysisAsync(ContextAt(location, new (string, string)[]
            {
                ("App/App.csproj", "<Project><ItemGroup><ProjectReference Include=\"..\\..\\outside\\Ext.csproj\" /></ItemGroup></Project>"),
                ("App/App.cs", "public class App {}"),
            }));

            Assert.False(analysis.Universe.IsComplete);
            Assert.Contains(analysis.Universe.Refusals,
                r => r.StartsWith("MissingOrCyclicProjectDependency", StringComparison.Ordinal));
            Assert.Null(Assert.Single(analysis.Projects).Verified);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task BenignNoWarnPropertyAppendDoesNotRefuseProject()
    {
        var analysis = await Prepare(
            ("App/App.csproj", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework><NoWarn>$(NoWarn);1591;NU1903</NoWarn></PropertyGroup></Project>"),
            ("App/App.cs", "namespace App; public class Greeter { public string Hi() => \"hi\"; }"));

        Assert.True(analysis.Universe.IsComplete, string.Join(";", analysis.Universe.Refusals));
        Assert.NotNull(Assert.Single(analysis.Projects).Verified);
    }

    [Fact]
    public async Task ConditionalAssemblyMetadataAndPackagePathNoneItemsDoNotRefuseProject()
    {
        var analysis = await Prepare(
            ("Playground/Playground.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><NoWarn>$(NoWarn);1591</NoWarn></PropertyGroup>
                  <ItemGroup Condition="'$(PlaygroundBuildRevision)' != ''">
                    <AssemblyMetadata Include="PlaygroundRevision" Value="$(PlaygroundBuildRevision)" />
                  </ItemGroup>
                  <ItemGroup>
                    <None Include="$(PkgLatticeDbSharp)/runtimes/linux-x64/native/liblattice.so" />
                    <None Include="samples.txt" />
                  </ItemGroup>
                </Project>
                """),
            ("Playground/Program.cs", "namespace Playground; public static class Program { public static int Main() => 0; }"));

        Assert.True(analysis.Universe.IsComplete, string.Join(";", analysis.Universe.Refusals));
        Assert.NotNull(Assert.Single(analysis.Projects).Verified);
    }

    [Fact]
    public async Task BenignNoWarnOnReferencedProjectDoesNotCascadeToDependent()
    {
        var analysis = await Prepare(
            ("Lib/Lib.csproj", "<Project><PropertyGroup><NoWarn>$(NoWarn);1591</NoWarn></PropertyGroup></Project>"),
            ("Lib/Lib.cs", "namespace Lib; public static class Math { public static int Answer() => 42; }"),
            ("App/App.csproj", "<Project><ItemGroup><ProjectReference Include=\"../Lib/Lib.csproj\" /></ItemGroup></Project>"),
            ("App/App.cs", "public class App { public int Read() => Lib.Math.Answer(); }"));

        Assert.True(analysis.Universe.IsComplete, string.Join(";", analysis.Universe.Refusals));
        Assert.All(analysis.Projects, project => Assert.NotNull(project.Verified));
    }

    [Theory]
    [InlineData("<Project><ItemGroup><Compile Include=\"$(ExtraSource)\" /></ItemGroup></Project>")]
    [InlineData("<Project><PropertyGroup><DefineConstants>$(Base);EXTRA</DefineConstants></PropertyGroup></Project>")]
    [InlineData("<Project><PropertyGroup Condition=\"'$(Configuration)' == 'Debug'\"><DefineConstants>DEBUG</DefineConstants></PropertyGroup></Project>")]
    [InlineData("<Project><ItemGroup><Compile Include=\"App.cs\" Condition=\"'$(X)' == '1'\" /></ItemGroup></Project>")]
    [InlineData("<Project><ItemGroup><ProjectReference Include=\"$(RefProject)\" /></ItemGroup></Project>")]
    [InlineData("<Project><ItemGroup><PackageReference Include=\"Unresolved\" Version=\"$(XVersion)\" /></ItemGroup></Project>")]
    [InlineData("<Project><ItemGroup><Reference Include=\"SomeLib\" /></ItemGroup></Project>")]
    [InlineData("<Project><Import Project=\"unknown.props\" /></Project>")]
    public async Task AnalyzedInputExpressionsAndExternalImportsStillRefuse(string project)
    {
        var analysis = await Prepare(
            ("App/App.csproj", project),
            ("App/App.cs", "public class App {}"));

        Assert.False(analysis.Universe.IsComplete);
        Assert.Contains(analysis.Universe.Refusals, r => r.Contains("UnsupportedProjectEvaluation", StringComparison.Ordinal));
        Assert.Null(Assert.Single(analysis.Projects).Verified);
    }

    [Theory]
    [InlineData("UnsupportedProjectEvaluation:deep/path/Project.csproj", "unsupported-project-evaluation")]
    [InlineData("MissingOrCyclicProjectDependency:App/App.csproj", "missing-or-cyclic-project-dependency")]
    [InlineData("StaleRestoredAssets:App/App.csproj (reason)", "stale-restored-assets")]
    [InlineData("MissingDeclaredProject:src/Missing/Missing.csproj", "missing-declared-project")]
    [InlineData("SomeFutureRefusal:unexpected", "some-future-refusal")]
    public void RefusalCategoryIsBoundedAndPathFree(string refusal, string expected)
    {
        var category = CSharpCodeGraphPlugin.RefusalCategory(refusal);
        Assert.Equal(expected, category);
        Assert.DoesNotContain('/', category);
        Assert.DoesNotContain('\\', category);
        Assert.DoesNotContain(':', category);
    }

    [Fact]
    public async Task RefusalCategoryNeverCarriesPathFragments()
    {
        var analysis = await Prepare(
            ("Bad/Bad.csproj", "<Project><PropertyGroup Condition=\"'$(Configuration)' == 'Debug'\"><DefineConstants>DEBUG</DefineConstants></PropertyGroup></Project>"),
            ("Bad/Bad.cs", "public class Bad {}"));
        Assert.False(analysis.Universe.IsComplete);
        Assert.NotEmpty(analysis.Universe.Refusals);
        Assert.All(analysis.Universe.Refusals, refusal =>
        {
            var category = CSharpCodeGraphPlugin.RefusalCategory(refusal);
            Assert.DoesNotContain('/', category);
            Assert.DoesNotContain('\\', category);
            Assert.DoesNotContain(':', category);
            Assert.Equal("unsupported-project-evaluation", category);
        });
    }
}
