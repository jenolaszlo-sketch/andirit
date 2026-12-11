using System.Diagnostics;
using Andirit;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Measures the MCP-layer freshness verification cost (rate-limited fingerprint check)
// against synthetic repositories of increasing size.

var services = new ServiceCollection();
services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
services.AddSingleton<AndiritHost>(_ => new AndiritHostBuilder().Build());
services.AddSingleton<IRefreshCoordinator>(sp =>
    new RefreshCoordinator(sp.GetRequiredService<AndiritHost>(), timeProvider: TimeProvider.System));
services.AddSingleton<ISemanticService, SemanticService>();
var sp = services.BuildServiceProvider();
var semantic = sp.GetRequiredService<ISemanticService>();

foreach (var fileCount in new[] { 100, 1_000, 10_000 })
{
    var dir = Path.Combine(Path.GetTempPath(), $"bench-{fileCount}-{Guid.NewGuid():N}"[..40]);
    Directory.CreateDirectory(dir);
    var sw = Stopwatch.StartNew();
    for (var i = 0; i < fileCount; i++)
    {
        var sub = Path.Combine(dir, $"d{i % 50}");
        Directory.CreateDirectory(sub);
        File.WriteAllText(Path.Combine(sub, $"File{i}.cs"),
            $"namespace N{i % 50} {{ public class C{i} {{ public void M{i}() {{}} }} }}");
    }
    sw.Stop();
    Console.WriteLine($"repo {fileCount,6} files ({dir}): created in {sw.ElapsedMilliseconds} ms");

    var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId($"bench:{fileCount}"), dir, null);
    var regSw = Stopwatch.StartNew();
    await semantic.RegisterRepositoryAsync(descriptor, CancellationToken.None);
    regSw.Stop();

    // First GetSnapshot after registration is inside the verification window; wait it out.
    await Task.Delay(400);

    // Warm window hit (rate-limited path): 200 calls
    var warmSw = Stopwatch.StartNew();
    for (var i = 0; i < 200; i++) semantic.GetSnapshot(descriptor.Id.Value);
    warmSw.Stop();

    // Cold verification path: one call after the window expired
    await Task.Delay(400);
    var coldSw = Stopwatch.StartNew();
    var snap = semantic.GetSnapshot(descriptor.Id.Value);
    coldSw.Stop();

    // Change one file, wait out the window, measure detection latency
    File.WriteAllText(Path.Combine(dir, "d0", "File0.cs"), "namespace N0 { public class C0 { public void M0Changed() {} } }");
    await Task.Delay(400);
    var detSw = Stopwatch.StartNew();
    var staleSnap = semantic.GetSnapshot(descriptor.Id.Value);
    detSw.Stop();

    Console.WriteLine($"  register={regSw.ElapsedMilliseconds} ms | warm x200={warmSw.ElapsedMilliseconds} ms ({warmSw.Elapsed.TotalMilliseconds / 200:F3} ms/call) | cold verify={coldSw.ElapsedMilliseconds} ms | detect-after-change={detSw.ElapsedMilliseconds} ms state={staleSnap?.State}");

    await semantic.UnregisterRepositoryAsync(descriptor.Id.Value, CancellationToken.None);
    Directory.Delete(dir, true);
}
Console.WriteLine("BENCH DONE");
