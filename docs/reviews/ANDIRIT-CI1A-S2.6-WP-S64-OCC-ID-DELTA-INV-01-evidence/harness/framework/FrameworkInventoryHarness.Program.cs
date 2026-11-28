using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andirit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace InvHarnessFw;

/// <summary>
/// Independent framework-inventory / reference-context harness (INV-02).
/// Exercises the production resolver and compiler path against isolated
/// reference-pack copies. Read-only with respect to production state.
/// </summary>
internal static class Program
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private static readonly CodeRepositoryId Repository = new("repo:delta-inv-framework");

    private static int Main(string[] args)
    {
        var cmd = args.Length > 0 ? args[0] : "";
        try
        {
            return cmd switch
            {
                "env" => Env(),
                "resolve" => Resolve(args[1]),
                "analyze" => Analyze(args[1], args[2]),
                "mkasm" => MakeAssembly(args[1], args[2], args[3], args[4]),
                _ => Fail($"unknown command '{cmd}'"),
            };
        }
        catch (TargetInvocationException wrapper) when (wrapper.InnerException is not null)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                command = cmd,
                outcome = "refused",
                exception = wrapper.InnerException.GetType().FullName,
                message = wrapper.InnerException.Message,
            }, JsonOpts));
            return 1;
        }
        catch (Exception exception)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                command = cmd,
                exception = exception.GetType().FullName,
                message = exception.Message,
            }, JsonOpts));
            return 2;
        }
    }

    private static int Fail(string message)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { error = message }, JsonOpts));
        return 2;
    }

    private static int Env()
    {
        var packsRoot = typeof(FrameworkReferenceResolver)
            .GetMethod("PacksRoot", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, null) as string;
        var list = typeof(FrameworkReferenceResolver)
            .GetField("SupportedTargetFrameworks", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null);
        var supported = ((System.Collections.IEnumerable)list!).Cast<string>().ToArray();
        var discovered = new List<string>();
        if (packsRoot is not null)
        {
            foreach (var family in Directory.EnumerateDirectories(packsRoot).OrderBy(d => d, StringComparer.Ordinal))
            {
                foreach (var version in Directory.EnumerateDirectories(family).OrderBy(d => d, StringComparer.Ordinal))
                {
                    var refDir = Path.Combine(version, "ref");
                    var tfms = Directory.Exists(refDir)
                        ? Directory.EnumerateDirectories(refDir).Select(Path.GetFileName).ToArray()
                        : Array.Empty<string?>();
                    discovered.Add($"{Path.GetFileName(family)}/{Path.GetFileName(version)} ref=[{string.Join(",", tfms)}]");
                }
            }
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            machine = Environment.MachineName,
            runtime_directory = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(),
            packs_root = packsRoot,
            supported_target_frameworks = supported,
            discovered_packs = discovered,
        }, JsonOpts));
        return 0;
    }

    private static int Resolve(string tfm)
    {
        FrameworkReferenceSet set;
        try
        {
            set = FrameworkReferenceResolver.Resolve(tfm);
        }
        catch (Exception exception)
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                tfm,
                outcome = "refused",
                exception = exception.GetType().FullName,
                message = exception.Message,
            }, JsonOpts));
            return 1;
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            tfm,
            outcome = "resolved",
            pack_family = set.PackFamily,
            pack_version = set.PackVersion,
            pack_directory_name = Path.GetFileName(set.PackDirectory.TrimEnd(Path.DirectorySeparatorChar)),
            reference_count = set.References.Length,
            reference_set_hash = set.ReferenceSetHash,
            references = set.References.Select(r => r.Identity).ToArray(),
        }, JsonOpts));
        return 0;
    }

    private static CodeGraphPluginContext Context(string targetFramework, string source, string sourceKind)
    {
        var project = $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>{targetFramework}</TargetFramework><AssemblyName>Probe</AssemblyName><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup><Compile Include=\"Probe.cs\" /></ItemGroup></Project>";
        return new CodeGraphPluginContext(Repository, null, new CodeIndexRunId("run:delta-inv"),
        [
            new CodeGraphSource("Probe/Probe.csproj",
                "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(project))),
                _ => ValueTask.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(project), writable: false))),
            new CodeGraphSource("Probe/Probe.cs",
                "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source))),
                _ => ValueTask.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(source), writable: false))),
        ]);
    }

    private static int Analyze(string tfm, string sourceKind)
    {
        var source = sourceKind switch
        {
            "plain" => "namespace Probe; public static class P { public static object O = new(); }",
            "half" => "namespace Probe; public static class P { public static System.Half H = (System.Half)1.0; public static System.Range R = 0..1; }",
            "marker" => "namespace Probe; public static class P { public static string T = Probe.Marker.Only.Tag; }",
            _ => "namespace Probe; public static class P { }",
        };
        var context = Context(tfm, source, sourceKind);
        var analysis = CSharpCodeGraphPlugin.PrepareAnalysisAsync(context).GetAwaiter().GetResult();
        var project = analysis.Projects.Single();
        var verified = project.Verified;
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            tfm,
            source_kind = sourceKind,
            universe_complete = analysis.Universe.IsComplete,
            universe_refusals = analysis.Universe.Refusals,
            project_target_framework = project.Project.TargetFramework,
            verified = verified is not null,
            descriptor_digest = verified?.Descriptor.DescriptorDigest,
            descriptor_contract_version = verified?.Descriptor.ContractVersion,
            descriptor_reference_count = verified?.Descriptor.References.Length,
            descriptor_references = verified?.Descriptor.References,
            compilation_reference_count = verified?.Compilation.References.Count(),
            reference_set_hash = ReferenceSetHashOrNull(tfm),
        }, JsonOpts));
        return 0;
    }

    private static string? ReferenceSetHashOrNull(string tfm)
    {
        try
        {
            return FrameworkReferenceResolver.Resolve(tfm).ReferenceSetHash;
        }
        catch (Exception exception)
        {
            return "refused: " + exception.GetType().Name;
        }
    }

    /// <summary>Compiles a tiny reference assembly used to mutate isolated packs.</summary>
    private static int MakeAssembly(string outPath, string assemblyName, string version, string marker)
    {
        var refDir = @"C:\Program Files\dotnet\packs\NETStandard.Library.Ref\2.1.0\ref\netstandard2.1";
        var references = Directory.EnumerateFiles(refDir, "*.dll")
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();
        var source = $@"namespace Probe.Marker;
public static class Only {{ public static string Tag => ""{marker}""; }}";
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, path: "Marker.cs")],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = File.Create(outPath);
        var result = compilation.Emit(stream);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            out_path = outPath,
            assembly_name = assemblyName,
            version,
            emit_success = result.Success,
            diagnostics = result.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.Id + ": " + d.GetMessage())
                .Take(10)
                .ToArray(),
        }, JsonOpts));
        return result.Success ? 0 : 3;
    }
}