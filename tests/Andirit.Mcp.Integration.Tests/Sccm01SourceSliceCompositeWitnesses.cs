using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andirit;
using Andirit.Mcp.Abstractions.Contracts;
using Andirit.Mcp.Server.Host;
using Andirit.Mcp.Tools.Registry;
using Andirit.Mcp.Tools.Services;
using Andirit.Refresh;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol.Types;
using Xunit;
using Xunit.Abstractions;

namespace Andirit.Mcp.Integration.Tests;

/// <summary>
/// Targeted SCCM-01 witnesses for opt-in verified source slicing and composite
/// context on the existing explore tool.
/// </summary>
public sealed class Sccm01SourceSliceCompositeWitnesses(ITestOutputHelper output)
{
    [Fact]
    public async Task BackwardCompatibility_SevenTools_DefaultExploreUnchanged_AndContextSchemaAdditive()
    {
        var tools = Andirit.Mcp.Abstractions.Tools.AndiritToolDefinitions.AllTools;
        Assert.Equal(7, tools.Count);
        var explore = tools.Single(tool => tool.Name == "explore");
        var schema = explore.InputSchema;
        Assert.True(schema.TryGetProperty("properties", out var properties));
        Assert.True(properties.TryGetProperty("context", out var contextSchema));
        Assert.Equal("object", contextSchema.GetProperty("type").GetString());
        Assert.DoesNotContain(
            schema.GetProperty("required").EnumerateArray(),
            item => item.GetString() == "context");

        var files = new Dictionary<string, byte[]>
        {
            ["Sample.cs"] = Utf8("""
                namespace Demo.Compat;

                public sealed class CompatType
                {
                    public int Value(int x) => x + 1;
                }
                """ + "\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);
        var legacy = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Compat.CompatType",
            detail = "standard",
        });
        Assert.False(legacy.IsError);
        using var legacyDoc = JsonDocument.Parse(legacy.Text);
        var root = legacyDoc.RootElement;
        Assert.True(root.TryGetProperty("symbol", out _));
        Assert.True(root.TryGetProperty("freshness", out _));
        Assert.True(root.TryGetProperty("truncation", out _));
        Assert.False(root.TryGetProperty("context", out _));
        Assert.False(root.TryGetProperty("sources", out _));
        Assert.False(root.TryGetProperty("relationships", out _));
        Assert.Equal("Current", root.GetProperty("freshness").GetProperty("state").GetString());

        var composite = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Compat.CompatType",
            context = new
            {
                includeSource = true,
                relationships = Array.Empty<string>(),
            },
        });
        Assert.False(composite.IsError);
        using var compositeDoc = JsonDocument.Parse(composite.Text);
        Assert.Equal("ok", compositeDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Demo.Compat.CompatType", compositeDoc.RootElement.GetProperty("seed").GetProperty("input").GetString());
    }

    [Fact]
    public async Task Slicing_DeclarationCSharp_LfCrlfBomUnicodeAndUtf16_ExactVerifiedTextAndRanges()
    {
        var lfText = string.Join("\n",
        [
            "namespace Demo.Lf;",
            "",
            "public sealed class LfType",
            "{",
            "    public int Add(int a, int b)",
            "    {",
            "        return a + b;",
            "    }",
            "}",
            "",
        ]);
        var crlfText = string.Join("\r\n",
        [
            "namespace Demo.Crlf;",
            "",
            "public sealed class CrlfType",
            "{",
            "    public int Value() => 7;",
            "}",
            "",
        ]);
        var unicodeText = string.Join("\n",
        [
            "namespace Demo.Uni;",
            "",
            "// 😀 emoji comment before declaration",
            "public sealed class UniType",
            "{",
            "    public string Greet() => \"😀\";",
            "}",
            "",
        ]);
        var utf16Text = string.Join("\r\n",
        [
            "namespace Demo.Utf16;",
            "",
            "public sealed class Utf16Type",
            "{",
            "    public int Value() => 9;",
            "}",
            "",
        ]);
        var utf16Bytes = Encoding.Unicode.GetPreamble()
            .Concat(Encoding.Unicode.GetBytes(utf16Text))
            .ToArray();
        var crlfBytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(crlfText))
            .ToArray();
        var files = new Dictionary<string, byte[]>
        {
            ["Lf.cs"] = Utf8(lfText),
            ["Crlf.cs"] = crlfBytes,
            ["Unicode.cs"] = Utf8(unicodeText),
            ["Utf16.cs"] = utf16Bytes,
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);

        var lf = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Lf.LfType",
            context = new { relationships = Array.Empty<string>() },
        });
        var lfSource = SingleSource(lf);
        Assert.Equal("verified", lfSource.GetProperty("status").GetString());
        Assert.Equal("verified", lfSource.GetProperty("verification").GetString());
        Assert.Equal("Lf.cs", lfSource.GetProperty("path").GetString());
        Assert.Equal(3, lfSource.GetProperty("range").GetProperty("startLine").GetInt32());
        Assert.Equal(1, lfSource.GetProperty("range").GetProperty("startColumn").GetInt32());
        Assert.Equal(9, lfSource.GetProperty("range").GetProperty("endLine").GetInt32());
        Assert.Equal(2, lfSource.GetProperty("range").GetProperty("endColumn").GetInt32());
        Assert.Equal("utf16-1-based-lines-columns-end-exclusive", lfSource.GetProperty("coordinateSystem").GetString());
        Assert.Equal(Sha256(files["Lf.cs"]), lfSource.GetProperty("contentIdentity").GetString());
        var expectedLfClass = string.Join("\n", lfText.Split('\n')[2..9]);
        Assert.Equal(expectedLfClass, lfSource.GetProperty("text").GetString());
        Assert.False(lfSource.GetProperty("truncated").GetBoolean());

        var method = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Lf.LfType.Add",
            context = new { relationships = Array.Empty<string>() },
        });
        var methodSource = SingleSource(method);
        Assert.Equal(5, methodSource.GetProperty("range").GetProperty("startLine").GetInt32());
        Assert.Equal(5, methodSource.GetProperty("range").GetProperty("startColumn").GetInt32());
        Assert.Equal(8, methodSource.GetProperty("range").GetProperty("endLine").GetInt32());
        Assert.Equal(6, methodSource.GetProperty("range").GetProperty("endColumn").GetInt32());
        var expectedMethod = "public int Add(int a, int b)\n    {\n        return a + b;\n    }";
        Assert.Equal(expectedMethod, methodSource.GetProperty("text").GetString());

        var crlf = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Crlf.CrlfType",
            context = new { relationships = Array.Empty<string>() },
        });
        var crlfSource = SingleSource(crlf);
        Assert.Equal("utf-8:bom", crlfSource.GetProperty("encoding").GetString());
        Assert.Equal(Sha256(crlfBytes), crlfSource.GetProperty("contentIdentity").GetString());
        Assert.Equal(
            string.Join("\r\n", crlfText.Split("\r\n")[2..6]),
            crlfSource.GetProperty("text").GetString());

        var unicode = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Uni.UniType.Greet",
            context = new { relationships = Array.Empty<string>() },
        });
        var unicodeSource = SingleSource(unicode);
        var unicodeLine = "    public string Greet() => \"😀\";";
        Assert.Equal(unicodeLine[4..], unicodeSource.GetProperty("text").GetString());
        Assert.Equal(5, unicodeSource.GetProperty("range").GetProperty("startColumn").GetInt32());
        // Columns are UTF-16 code units: emoji = 2; end column is exclusive.
        Assert.Equal(unicodeLine.Length + 1, unicodeSource.GetProperty("range").GetProperty("endColumn").GetInt32());
        Assert.Equal(Sha256(files["Unicode.cs"]), unicodeSource.GetProperty("contentIdentity").GetString());

        var utf16 = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Utf16.Utf16Type",
            context = new { relationships = Array.Empty<string>() },
        });
        var utf16Source = SingleSource(utf16);
        Assert.Equal("utf-16:bom", utf16Source.GetProperty("encoding").GetString());
        Assert.Equal(Sha256(utf16Bytes), utf16Source.GetProperty("contentIdentity").GetString());
        Assert.Contains("public sealed class Utf16Type", utf16Source.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Slicing_InvalidMissingAndUnsupportedLocator_DeclinedWithoutText()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["Sample.cs"] = Utf8("namespace Demo.Loc;\npublic sealed class LocType { public int M() => 1; }\n"),
            ["script.ts"] = Utf8("export function greet(name: string): string { return name; }\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);
        var ts = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "greet",
            context = new { relationships = Array.Empty<string>() },
        });
        using var tsDoc = JsonDocument.Parse(ts.Text);
        var tsSeed = "greet";
        if (tsDoc.RootElement.GetProperty("status").GetString() == "seed_ambiguous")
        {
            tsSeed = tsDoc.RootElement.GetProperty("seed").GetProperty("candidates")[0]
                .GetProperty("qualifiedName").GetString()!;
        }
        var tsResolved = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = tsSeed,
            context = new { relationships = Array.Empty<string>() },
        });
        using var tsResolvedDoc = JsonDocument.Parse(tsResolved.Text);
        Assert.Contains(
            tsResolvedDoc.RootElement.GetProperty("status").GetString(),
            new[] { "seed_ambiguous", "ok" });
        if (tsResolvedDoc.RootElement.GetProperty("status").GetString() == "ok")
        {
            var source = tsResolvedDoc.RootElement.GetProperty("sources").EnumerateArray().Single();
            Assert.Equal("unsupported_locator", source.GetProperty("status").GetString());
            Assert.False(source.TryGetProperty("text", out _));
        }
        var unsupportedLanguage = await SourceSliceResolver.ReadVerifiedFileAsync(
            repo.RepoRoot,
            "script.ts",
            "typescript",
            "penghou.hetu.typescript",
            Sha256(files["script.ts"]),
            4096,
            4096,
            CancellationToken.None);
        Assert.Equal(SourceFileStatus.UnsupportedLocator, unsupportedLanguage.Status);
        Assert.Null(unsupportedLanguage.Text);

        var text = "namespace Demo.Loc;\npublic sealed class LocType { public int M() => 1; }\n";
        var lines = SourceSliceResolver.BuildLines(text);
        var line2 = text.Split('\n')[1];
        var marker = "M() => 1;";
        var markerStart = line2.IndexOf(marker, StringComparison.Ordinal);
        var validLocation = new CodeLocation(
            "Sample.cs",
            1 + 1,
            markerStart + 1,
            1 + 1,
            markerStart + marker.Length + 1);
        var valid = SourceSliceResolver.MapSpan(text, lines, validLocation, 0);
        Assert.True(valid.Valid);
        Assert.Equal(marker, text.Substring(valid.StartOffset, valid.EndOffset - valid.StartOffset));

        var outOfRangeLine = SourceSliceResolver.MapSpan(text, lines, new CodeLocation("Sample.cs", 99, 1, 99, 2), 0);
        Assert.False(outOfRangeLine.Valid);
        var outOfRangeColumn = SourceSliceResolver.MapSpan(text, lines, new CodeLocation("Sample.cs", 2, 1, 2, 999), 0);
        Assert.False(outOfRangeColumn.Valid);
        var surrogateText = "a😀b";
        var surrogateLines = SourceSliceResolver.BuildLines(surrogateText);
        var splitSurrogate = SourceSliceResolver.MapSpan(surrogateText, surrogateLines, new CodeLocation("x.cs", 1, 2, 1, 3), 0);
        Assert.False(splitSurrogate.Valid);
        var wholeSurrogate = SourceSliceResolver.MapSpan(surrogateText, surrogateLines, new CodeLocation("x.cs", 1, 2, 1, 4), 0);
        Assert.True(wholeSurrogate.Valid);
        Assert.Equal("😀", surrogateText.Substring(wholeSurrogate.StartOffset, wholeSurrogate.EndOffset - wholeSurrogate.StartOffset));
    }

    [Fact]
    public async Task Currentness_RequireCurrentStaleRefused_AllowStaleMatchesOnlyVerifiedContent()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["Target.cs"] = Utf8("namespace Demo.Cur;\npublic sealed class Target { public int Value() => 1; }\n"),
            ["Other.cs"] = Utf8("namespace Demo.Cur;\npublic sealed class Other { public int OtherValue() => 2; }\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);

        // Unchanged other file makes the published graph stale without changing Target.cs.
        await Task.Delay(30);
        File.WriteAllBytes(Path.Combine(repo.RepoRoot, "Other.cs"), Utf8(
            "namespace Demo.Cur;\npublic sealed class Other { public int OtherValue() => 222; }\n"));
        await Task.Delay(400);

        var refused = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Cur.Target.Value",
            freshnessPolicy = "require_current",
            context = new { relationships = Array.Empty<string>() },
        }, expectError: false);
        Assert.False(refused.IsError);
        using var refusedDoc = JsonDocument.Parse(refused.Text);
        Assert.Equal("refused", refusedDoc.RootElement.GetProperty("status").GetString());
        Assert.False(refusedDoc.RootElement.GetProperty("sources").EnumerateArray().Any());
        Assert.False(refusedDoc.RootElement.GetProperty("relationships").EnumerateArray().Any());
        Assert.Equal(0, refusedDoc.RootElement.GetProperty("symbols").GetArrayLength());

        var staleMatching = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Cur.Target.Value",
            freshnessPolicy = "allow_stale",
            context = new { relationships = Array.Empty<string>() },
        });
        using var staleDoc = JsonDocument.Parse(staleMatching.Text);
        Assert.Equal("ok", staleDoc.RootElement.GetProperty("status").GetString());
        var source = staleDoc.RootElement.GetProperty("sources").EnumerateArray().Single();
        Assert.Equal("stale_but_matching", source.GetProperty("status").GetString());
        Assert.Equal("stale_but_matching", source.GetProperty("verification").GetString());
        Assert.Equal("public int Value() => 1;", source.GetProperty("text").GetString());

        // Change the requested source itself: text must be omitted even under allow_stale.
        File.WriteAllBytes(Path.Combine(repo.RepoRoot, "Target.cs"), Utf8(
            "namespace Demo.Cur;\npublic sealed class Target { public int Value() => 9; }\n"));
        await Task.Delay(400);
        var changed = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Cur.Target.Value",
            freshnessPolicy = "allow_stale",
            context = new { relationships = Array.Empty<string>() },
        });
        using var changedDoc = JsonDocument.Parse(changed.Text);
        var changedSource = changedDoc.RootElement.GetProperty("sources").EnumerateArray().Single();
        Assert.Equal("content_mismatch", changedSource.GetProperty("status").GetString());
        Assert.False(changedSource.TryGetProperty("text", out _));
        Assert.False(changedSource.GetProperty("truncated").GetBoolean());

        File.Delete(Path.Combine(repo.RepoRoot, "Target.cs"));
        var deleted = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Cur.Target.Value",
            freshnessPolicy = "allow_stale",
            context = new { relationships = Array.Empty<string>() },
        });
        using var deletedDoc = JsonDocument.Parse(deleted.Text);
        var deletedSource = deletedDoc.RootElement.GetProperty("sources").EnumerateArray().Single();
        Assert.Equal("missing", deletedSource.GetProperty("status").GetString());
        Assert.False(deletedSource.TryGetProperty("text", out _));
    }

    [Fact]
    public async Task Currentness_IncompleteAnalysis_RequireRefusedAllowStaleLabeled()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["Good.cs"] = Utf8("namespace Demo.Inc;\npublic sealed class Good { public int Value() => 1; }\n"),
            ["Broken.cs"] = Utf8("namespace Demo.Inc;\npublic sealed class Broken { public void M( { }\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);
        var refused = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Inc.Good.Value",
            freshnessPolicy = "require_current",
            context = new { relationships = Array.Empty<string>() },
        });
        using var refusedDoc = JsonDocument.Parse(refused.Text);
        Assert.Equal("refused", refusedDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal("analysis_incomplete", refusedDoc.RootElement.GetProperty("freshness").GetProperty("reasonCode").GetString());
        Assert.Equal("analysis_incomplete", refusedDoc.RootElement.GetProperty("reasonCode").GetString());
        Assert.Equal("Stale", refusedDoc.RootElement.GetProperty("freshness").GetProperty("state").GetString());

        var stale = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Inc.Good.Value",
            freshnessPolicy = "allow_stale",
            context = new { relationships = Array.Empty<string>() },
        });
        using var staleDoc = JsonDocument.Parse(stale.Text);
        Assert.Equal("ok", staleDoc.RootElement.GetProperty("status").GetString());
        var source = staleDoc.RootElement.GetProperty("sources").EnumerateArray().Single();
        Assert.Equal("stale_but_matching", source.GetProperty("status").GetString());
        Assert.Equal("public int Value() => 1;", source.GetProperty("text").GetString());
    }

    [Fact]
    public async Task PublicationRace_ChangeBetweenGraphAndFinalAssembly_ReturnsNoMixedFactsOrText()
    {
        var inner = new InMemoryCodeGraphStore();
        var wrapper = new FlippingPublicationStore(inner);
        var files = new Dictionary<string, byte[]>
        {
            ["Race.cs"] = Utf8("namespace Demo.Race;\npublic sealed class RaceType { public int Value() => 1; }\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files, wrapper);
        wrapper.ResetAndFlipAfter(1);
        var raced = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Race.RaceType.Value",
            context = new
            {
                includeSource = true,
                relationships = new[] { "callers" },
            },
        });
        Assert.False(raced.IsError);
        using var doc = JsonDocument.Parse(raced.Text);
        Assert.Equal("publication_changed", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("symbols").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("relationships").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("sources").GetArrayLength());
        Assert.DoesNotContain("public int Value", raced.Text);
        Assert.True(doc.RootElement.GetProperty("sources").GetArrayLength() == 0);
    }

    [Fact]
    public async Task Containment_RejectsTraversalRootedColonUncDeviceAndOutsidePaths()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-contain-" + Guid.NewGuid().ToString("N")[..8]);
        var root = Path.Combine(baseDir, "repo");
        var outside = Path.Combine(baseDir, "outside");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        try
        {
            var insideBytes = Utf8("namespace X;\nclass A {}\n");
            var outsideBytes = Utf8("namespace X;\nclass Secret {}\n");
            File.WriteAllBytes(Path.Combine(root, "Inside.cs"), insideBytes);
            File.WriteAllBytes(Path.Combine(outside, "Secret.cs"), outsideBytes);
            var hash = Sha256(insideBytes);
            var badPaths = new[]
            {
                "../outside/Secret.cs",
                "/outside/Secret.cs",
                "C:/outside/Secret.cs",
                "..\\outside\\Secret.cs",
                "Inside.cs:stream",
                "\\\\server\\share\\Secret.cs",
                "CON.cs",
                "NUL.cs",
                "Inside.cs.",
                "sub/../Inside.cs",
            };
            foreach (var bad in badPaths)
            {
                var result = await SourceSliceResolver.ReadVerifiedFileAsync(
                    root,
                    bad,
                    "csharp",
                    "penghou.hetu.csharp",
                    hash,
                    4096,
                    4096,
                    CancellationToken.None);
                Assert.True(
                    result.Status is SourceFileStatus.DeniedPath or SourceFileStatus.Missing,
                    $"path '{bad}' unexpectedly returned {result.Status}");
                Assert.Null(result.Text);
            }

            var missing = await SourceSliceResolver.ReadVerifiedFileAsync(
                root,
                "Missing.cs",
                "csharp",
                "penghou.hetu.csharp",
                hash,
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Missing, missing.Status);
            Assert.Null(missing.Text);

            var good = await SourceSliceResolver.ReadVerifiedFileAsync(
                root,
                "Inside.cs",
                "csharp",
                "penghou.hetu.csharp",
                hash,
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Verified, good.Status);
            Assert.Contains("class A", good.Text);
        }
        finally
        {
            Directory.Delete(baseDir, true);
        }
    }

    [Fact]
    public async Task Containment_JunctionEscape_DeniedWithoutReadingExternalSentinel()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-junction-" + Guid.NewGuid().ToString("N")[..8]);
        var root = Path.Combine(baseDir, "repo");
        var outside = Path.Combine(baseDir, "external");
        var link = Path.Combine(root, "link");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        var sentinelText = "namespace Secret;\npublic sealed class Sentinel { public string Value() => \"SCCM_SENTINEL\"; }\n";
        var sentinelBytes = Utf8(sentinelText);
        var sentinelPath = Path.Combine(outside, "Sentinel.cs");
        File.WriteAllBytes(sentinelPath, sentinelBytes);
        bool linked = false;
        try
        {
            linked = TryCreateJunction(link, outside);
            if (!linked)
                return; // platform control unavailable: test discloses skip through no assertion
            var result = await SourceSliceResolver.ReadVerifiedFileAsync(
                root,
                "link/Sentinel.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(sentinelBytes),
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.DeniedPath, result.Status);
            Assert.Equal("reparse_point_rejected", result.Reason);
            Assert.Null(result.Text);
            Assert.DoesNotContain("SCCM_SENTINEL", JsonSerializer.Serialize(result));
        }
        finally
        {
            if (linked)
            {
                try { Directory.Delete(link, false); } catch { }
            }
            try { Directory.Delete(baseDir, true); } catch { }
        }
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Containment_ConcurrentWriteNeverReturnsMismatchedSnippet()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-race-" + Guid.NewGuid().ToString("N")[..8]);
        var root = Path.Combine(baseDir, "repo");
        Directory.CreateDirectory(root);
        try
        {
            var originalText = "namespace Race;\npublic sealed class R { public int Value() => 1; }\n";
            var changedText = "namespace Race;\npublic sealed class R { public int Value() => 999999; }\n";
            var originalBytes = Utf8(originalText);
            var filePath = Path.Combine(root, "R.cs");
            File.WriteAllBytes(filePath, originalBytes);
            var expectedHash = Sha256(originalBytes);
            using var cts = new CancellationTokenSource();
            var writer = Task.Run(() =>
            {
                int i = 0;
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        File.WriteAllBytes(filePath, i++ % 2 == 0 ? Utf8(changedText) : originalBytes);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            });
            try
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    var result = await SourceSliceResolver.ReadVerifiedFileAsync(
                        root,
                        "R.cs",
                        "csharp",
                        "penghou.hetu.csharp",
                        expectedHash,
                        4096,
                        4096,
                        CancellationToken.None);
                    if (result.Status == SourceFileStatus.Verified)
                    {
                        Assert.Equal(originalText, result.Text);
                        Assert.Equal(expectedHash, result.ContentHash);
                    }
                    else
                    {
                        Assert.Null(result.Text);
                    }
                }
            }
            finally
            {
                cts.Cancel();
                await writer;
            }
        }
        finally
        {
            Directory.Delete(baseDir, true);
        }
    }

    [Fact]
    public async Task Composition_AmbiguityOverloadPartialType_directionalRelationshipsAndDedupe()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["Overloads.cs"] = Utf8("""
                namespace Demo.Over
                {
                    public sealed class Calc
                    {
                        public int Compute(int value) => value;
                        public int Compute(string value) => value.Length;
                    }
                }
                """ + "\n"),
            ["Part1.cs"] = Utf8("namespace Demo.Parts;\npublic partial class Split { public int One() => 1; }\n"),
            ["Part2.cs"] = Utf8("namespace Demo.Parts;\npublic partial class Split { public int Two() => 2; }\n"),
            ["Graph.cs"] = Utf8("""
                namespace Demo.Graph
                {
                    public interface IWorker
                    {
                        int Work(int value);
                    }

                    public sealed class Worker : IWorker
                    {
                        public int Work(int value) => value + 1;
                    }

                    public sealed class Caller
                    {
                        public int Run(int value)
                        {
                            var worker = new Worker();
                            var first = worker.Work(value);
                            return worker.Work(first);
                        }
                    }
                }
                """ + "\n"),
            ["Ts.ts"] = Utf8("export function greetTs(name: string): string { return name; }\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);

        var ambiguous = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Over.Calc.Compute",
            context = new { relationships = Array.Empty<string>() },
        });
        using var ambiguousDoc = JsonDocument.Parse(ambiguous.Text);
        var ambiguousRoot = ambiguousDoc.RootElement;
        Assert.Equal("seed_ambiguous", ambiguousRoot.GetProperty("status").GetString());
        Assert.Equal("ambiguous", ambiguousRoot.GetProperty("seed").GetProperty("resolution").GetString());
        var candidates = ambiguousRoot.GetProperty("seed").GetProperty("candidates").EnumerateArray().ToArray();
        Assert.Equal(2, candidates.Length);
        Assert.All(candidates, candidate => Assert.True(candidate.TryGetProperty("id", out _)));
        Assert.Equal(0, ambiguousRoot.GetProperty("sources").GetArrayLength());
        Assert.Equal(0, ambiguousRoot.GetProperty("relationships").GetArrayLength());

        var chosenQualifiedName = candidates[0].GetProperty("qualifiedName").GetString()!;
        var resolved = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = chosenQualifiedName,
            context = new { relationships = Array.Empty<string>() },
        });
        using var resolvedDoc = JsonDocument.Parse(resolved.Text);
        Assert.Equal("ok", resolvedDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, resolvedDoc.RootElement.GetProperty("sources").GetArrayLength());
        Assert.Equal("verified", resolvedDoc.RootElement.GetProperty("sources")[0].GetProperty("status").GetString());

        var partial = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Parts.Split",
            context = new { includeSource = true, relationships = Array.Empty<string>() },
        });
        using var partialDoc = JsonDocument.Parse(partial.Text);
        var partialSources = partialDoc.RootElement.GetProperty("sources").EnumerateArray().ToArray();
        Assert.Equal(2, partialSources.Length);
        Assert.Contains(partialSources, source => source.GetProperty("path").GetString() == "Part1.cs");
        Assert.Contains(partialSources, source => source.GetProperty("path").GetString() == "Part2.cs");
        Assert.All(partialSources, source => Assert.Equal("verified", source.GetProperty("status").GetString()));

        var flow = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Graph.Caller.Run",
            context = new
            {
                includeSource = true,
                includeRelatedSource = true,
                relationships = new[] { "callees", "callers" },
            },
        });
        using var flowDoc = JsonDocument.Parse(flow.Text);
        var flowRoot = flowDoc.RootElement;
        Assert.Equal("ok", flowRoot.GetProperty("status").GetString());
        var relationships = flowRoot.GetProperty("relationships").EnumerateArray().ToArray();
        Assert.Contains(relationships, relation =>
            relation.GetProperty("relationship").GetString() == "callees" &&
            relation.GetProperty("direction").GetString() == "outgoing" &&
            relation.GetProperty("kind").GetString() == "calls");
        Assert.All(relationships, relation =>
        {
            Assert.True(relation.TryGetProperty("from", out _));
            Assert.True(relation.TryGetProperty("to", out _));
            Assert.True(relation.TryGetProperty("edgeId", out _));
        });
        var flowSources = flowRoot.GetProperty("sources").EnumerateArray().ToArray();
        var windows = flowSources.Select(source =>
            source.GetProperty("path").GetString() + ":" +
            source.GetProperty("range").GetProperty("startLine").GetInt32() + ":" +
            source.GetProperty("range").GetProperty("startColumn").GetInt32() + ":" +
            source.GetProperty("range").GetProperty("endLine").GetInt32() + ":" +
            source.GetProperty("range").GetProperty("endColumn").GetInt32()).ToArray();
        Assert.Equal(windows.Length, windows.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(flowSources, source => source.GetProperty("text").GetString()!.Contains("worker.Work(value)"));
        Assert.All(flowRoot.GetProperty("symbols").EnumerateArray(), symbol =>
        {
            Assert.True(symbol.TryGetProperty("sourceRefs", out var refs));
            foreach (var reference in refs.EnumerateArray())
            {
                Assert.Contains(flowSources, source => source.GetProperty("id").GetString() == reference.GetString());
            }
        });

        var ts = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Graph.Worker.Work",
            context = new { relationships = Array.Empty<string>() },
        });
        using var tsDoc = JsonDocument.Parse(ts.Text);
        var tsSource = tsDoc.RootElement.GetProperty("sources")[0];
        Assert.Equal("verified", tsSource.GetProperty("status").GetString());
        Assert.DoesNotContain("greetTs", ts.Text);

        var unsupportedTs = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "greetTs",
            context = new { relationships = Array.Empty<string>() },
        });
        using var unsupportedDoc = JsonDocument.Parse(unsupportedTs.Text);
        if (unsupportedDoc.RootElement.GetProperty("status").GetString() == "ok")
        {
            var unsupportedSource = unsupportedDoc.RootElement.GetProperty("sources")[0];
            Assert.Equal("unsupported_locator", unsupportedSource.GetProperty("status").GetString());
            Assert.False(unsupportedSource.TryGetProperty("text", out _));
        }
    }

    [Fact]
    public async Task Composition_FilteringBeforeLimit_StableOrderingAndRepeatedRequestByteIdentical()
    {
        var builder = new StringBuilder();
        builder.AppendLine("namespace Demo.Limits;");
        builder.AppendLine("public sealed class Target { public int Hit() => 1; }");
        builder.AppendLine("public sealed class CallerA { public int Run(Target target) => target.Hit(); }");
        builder.AppendLine("public sealed class CallerB { public int Run(Target target) => target.Hit(); }");
        builder.AppendLine("public sealed class CallerC { public int Run(Target target) => target.Hit(); }");
        var files = new Dictionary<string, byte[]> { ["Limits.cs"] = Utf8(builder.ToString()) };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);
        var args = new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Limits.Target.Hit",
            context = new
            {
                includeSource = true,
                includeRelatedSource = false,
                relationships = new[] { "callers" },
                maxRelationships = 1,
            },
        };
        var first = await InvokeAsync(repo.Registry, "explore", args);
        var second = await InvokeAsync(repo.Registry, "explore", args);
        Assert.Equal(first.Text, second.Text);
        using var doc = JsonDocument.Parse(first.Text);
        var root = doc.RootElement;
        var relationships = root.GetProperty("relationships").EnumerateArray().ToArray();
        Assert.Single(relationships);
        Assert.Equal(1, root.GetProperty("truncation").GetProperty("returnedRelationships").GetInt32());
        Assert.True(root.GetProperty("truncation").GetProperty("totalRelationships").GetInt32() >= 3);
        Assert.True(root.GetProperty("truncation").GetProperty("isTruncated").GetBoolean());
        Assert.Contains("relationship_limit", root.GetProperty("truncation").GetProperty("reasons")
            .EnumerateArray().Select(item => item.GetString()));
        Assert.Equal("partial", root.GetProperty("completeness").GetProperty("graph").GetString());

        var unsupported = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Limits.Target.Hit",
            context = new { relationships = new[] { "dynamic-dispatch" } },
        }, expectError: true);
        Assert.True(unsupported.IsError);
        using var errorDoc = JsonDocument.Parse(unsupported.Text);
        Assert.Equal("invalid_argument", errorDoc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Bounds_FileSizeAggregateReadResponseBytesUnicodeTruncationAndEscaping()
    {
        var largeBody = string.Join("\n", Enumerable.Range(0, 80).Select(i => $"        // line {i:D3} padding padding padding"));
        var largeText = "namespace Demo.Big;\npublic sealed class BigType\n{\n    public int Large()\n    {\n" +
                        largeBody + "\n        return 1;\n    }\n}\n";
        var esc = string.Concat(Enumerable.Repeat("quo\\\"te\\\\slash😀", 400));
        var declarationText = "public string Quote() => \"" + esc + "\";";
        var responseText = "namespace Demo.Resp;\npublic sealed class RespType\n{\n    " + declarationText + "\n}\n";
        var padding = string.Concat(Enumerable.Repeat("padding ", 28));
        var partialOne = "namespace Demo.Agg;\npublic partial class Split\n{\n    public int One() => 1; // " + padding + "\n}\n";
        var partialTwo = "namespace Demo.Agg;\npublic partial class Split\n{\n    public int Two() => 2; // " + padding + "\n}\n";
        int aggregateLimit = Utf8(partialOne).Length + 10;
        var files = new Dictionary<string, byte[]>
        {
            ["Big.cs"] = Utf8(largeText),
            ["Resp.cs"] = Utf8(responseText),
            ["Agg1.cs"] = Utf8(partialOne),
            ["Agg2.cs"] = Utf8(partialTwo),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);

        var tooLarge = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Big.BigType.Large",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxBytesPerFile = 256,
            },
        });
        using var tooLargeDoc = JsonDocument.Parse(tooLarge.Text);
        var largeSource = tooLargeDoc.RootElement.GetProperty("sources")[0];
        Assert.Equal("file_too_large", largeSource.GetProperty("status").GetString());
        Assert.False(largeSource.TryGetProperty("text", out _));

        var responseBudget = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Resp.RespType.Quote",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxResponseBytes = 4096,
            },
        });
        Assert.True(Utf8(responseBudget.Text).Length <= 4096,
            $"response was {Utf8(responseBudget.Text).Length} UTF-8 bytes: {responseBudget.Text[..Math.Min(300, responseBudget.Text.Length)]}");
        using var responseDoc = JsonDocument.Parse(responseBudget.Text);
        var responseSource = responseDoc.RootElement.GetProperty("sources")[0];
        Assert.Equal("truncated", responseSource.GetProperty("status").GetString());
        Assert.Equal("verified", responseSource.GetProperty("verification").GetString());
        Assert.True(responseSource.GetProperty("truncated").GetBoolean());
        Assert.True(responseSource.TryGetProperty("text", out var truncatedTextElement));
        var truncatedText = truncatedTextElement.GetString()!;
        Assert.True(truncatedText.Length > 0);
        Assert.True(truncatedText.Length < declarationText.Length);
        Assert.StartsWith(truncatedText, declarationText);
        Assert.Contains("response_byte_limit", responseDoc.RootElement.GetProperty("truncation").GetProperty("reasons")
            .EnumerateArray().Select(item => item.GetString()));
        if (truncatedText.Length > 0)
        {
            Assert.False(char.IsHighSurrogate(truncatedText[^1]));
        }
        Assert.True(responseDoc.RootElement.GetProperty("truncation").GetProperty("isTruncated").GetBoolean());

        var tinyBudget = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Resp.RespType.Quote",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxResponseBytes = 2048,
            },
        });
        Assert.True(Utf8(tinyBudget.Text).Length <= 2048,
            $"tiny response was {Utf8(tinyBudget.Text).Length} UTF-8 bytes");
        using var tinyDoc = JsonDocument.Parse(tinyBudget.Text);
        Assert.Equal("response_budget_exceeded", tinyDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal(0, tinyDoc.RootElement.GetProperty("sources").GetArrayLength());

        var aggregate = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Agg.Split",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxBytesPerFile = 4096,
                maxTotalReadBytes = aggregateLimit,
                maxSpans = 4,
            },
        });
        using var aggregateDoc = JsonDocument.Parse(aggregate.Text);
        var aggregateSources = aggregateDoc.RootElement.GetProperty("sources").EnumerateArray().ToArray();
        Assert.Equal(2, aggregateSources.Length);
        Assert.Equal("budget_exhausted", aggregateSources[1].GetProperty("status").GetString());
        Assert.False(aggregateSources[1].TryGetProperty("text", out _));

        var spanLimit = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Agg.Split",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxSpans = 1,
            },
        });
        using var spanDoc = JsonDocument.Parse(spanLimit.Text);
        var spanSources = spanDoc.RootElement.GetProperty("sources").EnumerateArray().ToArray();
        Assert.Equal("verified", spanSources[0].GetProperty("status").GetString());
        Assert.Equal("omitted_limit", spanSources[1].GetProperty("status").GetString());
        Assert.Contains("source_span_limit", spanDoc.RootElement.GetProperty("truncation").GetProperty("reasons")
            .EnumerateArray().Select(item => item.GetString()));

        var fileLimit = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.Agg.Split",
            context = new
            {
                relationships = Array.Empty<string>(),
                maxFiles = 1,
            },
        });
        using var fileDoc = JsonDocument.Parse(fileLimit.Text);
        var fileSources = fileDoc.RootElement.GetProperty("sources").EnumerateArray().ToArray();
        Assert.Equal("verified", fileSources[0].GetProperty("status").GetString());
        Assert.Equal("omitted_limit", fileSources[1].GetProperty("status").GetString());
        Assert.Contains("source_file_limit", fileDoc.RootElement.GetProperty("truncation").GetProperty("reasons")
            .EnumerateArray().Select(item => item.GetString()));
    }

    [Fact]
    public async Task Bounds_CancellationHonoredAndNeighbourLinesExpandedVerified()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["Neighbour.cs"] = Utf8("namespace Demo.N;\npublic sealed class NType\n{\n    // line before\n    public int Value() => 1;\n    // line after\n}\n"),
        };
        await using var repo = await Sccm01TestRepository.CreateAsync(files);
        var expanded = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Demo.N.NType.Value",
            context = new
            {
                relationships = Array.Empty<string>(),
                neighbourLines = 1,
            },
        });
        using var doc = JsonDocument.Parse(expanded.Text);
        var source = doc.RootElement.GetProperty("sources")[0];
        Assert.Equal("verified", source.GetProperty("status").GetString());
        Assert.Equal(4, source.GetProperty("range").GetProperty("startLine").GetInt32());
        Assert.Equal(1, source.GetProperty("range").GetProperty("startColumn").GetInt32());
        Assert.Equal(6, source.GetProperty("range").GetProperty("endLine").GetInt32());
        Assert.True(source.TryGetProperty("requestedRange", out var requestedRange));
        Assert.Equal(5, requestedRange.GetProperty("startLine").GetInt32());
        var text = source.GetProperty("text").GetString()!;
        Assert.Contains("// line before", text);
        Assert.Contains("public int Value() => 1;", text);
        Assert.Contains("// line after", text);
        Assert.Equal(Sha256(files["Neighbour.cs"]), source.GetProperty("contentIdentity").GetString());

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await SourceSliceResolver.ReadVerifiedFileAsync(
                repo.RepoRoot,
                "Neighbour.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(files["Neighbour.cs"]),
                4096,
                4096,
                cts.Token));
    }

    [Fact]
    public async Task CrossRepository_SameRelativePathNeverLeaksOtherRepositorySource()
    {
        var filesA = new Dictionary<string, byte[]>
        {
            ["Shared.cs"] = Utf8("namespace Demo.Shared;\npublic sealed class Shared { public int Value() => 111; }\n"),
        };
        var filesB = new Dictionary<string, byte[]>
        {
            ["Shared.cs"] = Utf8("namespace Demo.Shared;\npublic sealed class Shared { public int Value() => 222; }\n"),
        };
        await using var repoA = await Sccm01TestRepository.CreateAsync(filesA, repoId: "sccm:repo-a");
        await using var repoB = await Sccm01TestRepository.CreateAsync(filesB, repoId: "sccm:repo-b");
        var a = await InvokeAsync(repoA.Registry, "explore", new
        {
            repositoryId = repoA.RepositoryId,
            symbol = "Demo.Shared.Shared.Value",
            context = new { relationships = Array.Empty<string>() },
        });
        using var aDoc = JsonDocument.Parse(a.Text);
        Assert.Equal("111", aDoc.RootElement.GetProperty("sources")[0].GetProperty("text").GetString()!
            .Split("=> ")[1].Split(';')[0]);
        Assert.DoesNotContain("222", a.Text);
        var b = await InvokeAsync(repoB.Registry, "explore", new
        {
            repositoryId = repoB.RepositoryId,
            symbol = "Demo.Shared.Shared.Value",
            context = new { relationships = Array.Empty<string>() },
        });
        using var bDoc = JsonDocument.Parse(b.Text);
        Assert.Contains("222", bDoc.RootElement.GetProperty("sources")[0].GetProperty("text").GetString());
        Assert.DoesNotContain("111", b.Text);
    }

    private static async Task<(bool IsError, string Text)> InvokeAsync(
        ToolRegistry registry,
        string tool,
        object arguments,
        bool expectError = false)
    {
        var element = JsonSerializer.SerializeToElement(arguments);
        var response = await registry.InvokeAsync(tool, element, CancellationToken.None);
        Assert.Equal(expectError, response.IsError);
        Assert.NotNull(response.Content);
        var text = response.Content![0].Text ?? string.Empty;
        if (!expectError)
        {
            using var _ = JsonDocument.Parse(text);
        }
        return (response.IsError, text);
    }

    [Fact]
    public async Task Slicing_EncodingBomVariantsInvalidEncodingsLimitsAndLineBreakMapping()
    {
        var dir = Path.Combine(Path.GetTempPath(), "andirit-sccm-encoding-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        try
        {
            async Task<(SourceFileReadResult Result, string ExpectedEncoding)> ReadCase(
                string name, byte[] bytes, int perFileLimit = 4096, int totalRemaining = 4096)
            {
                File.WriteAllBytes(Path.Combine(dir, name), bytes);
                var result = await SourceSliceResolver.ReadVerifiedFileAsync(
                    dir, name, "csharp", "penghou.hetu.csharp", Sha256(bytes),
                    perFileLimit, totalRemaining, CancellationToken.None);
                return (result, string.Empty);
            }

            var empty = await ReadCase("Empty.cs", []);
            Assert.Equal(SourceFileStatus.Verified, empty.Result.Status);
            Assert.Equal(string.Empty, empty.Result.Text);
            Assert.Equal("utf-8:no-bom", empty.Result.Encoding);

            var utf8Bom = await ReadCase("Utf8Bom.cs", [0xef, 0xbb, 0xbf, .. Utf8("class A {}\n")]);
            Assert.Equal(SourceFileStatus.Verified, utf8Bom.Result.Status);
            Assert.Equal("utf-8:bom", utf8Bom.Result.Encoding);
            Assert.Equal("class A {}\n", utf8Bom.Result.Text);

            var utf16Le = await ReadCase("Utf16Le.cs", [0xff, 0xfe, .. Encoding.Unicode.GetBytes("ab\r\ncd")]);
            Assert.Equal(SourceFileStatus.Verified, utf16Le.Result.Status);
            Assert.Equal("utf-16:bom", utf16Le.Result.Encoding);
            Assert.Equal("ab\r\ncd", utf16Le.Result.Text);

            var utf16Be = await ReadCase("Utf16Be.cs", [0xfe, 0xff, .. Encoding.BigEndianUnicode.GetBytes("xy")]);
            Assert.Equal(SourceFileStatus.Verified, utf16Be.Result.Status);
            Assert.Equal("utf-16BE:bom", utf16Be.Result.Encoding);
            Assert.Equal("xy", utf16Be.Result.Text);

            var utf32Le = await ReadCase("Utf32Le.cs", [0xff, 0xfe, 0, 0, .. Encoding.UTF32.GetBytes("z")]);
            Assert.Equal(SourceFileStatus.Verified, utf32Le.Result.Status);
            Assert.Equal("utf-32:bom", utf32Le.Result.Encoding);
            Assert.Equal("z", utf32Le.Result.Text);

            var utf32Be = await ReadCase("Utf32Be.cs", [0, 0, 0xfe, 0xff, .. new UTF32Encoding(true, true, false).GetBytes("w")]);
            Assert.Equal(SourceFileStatus.Verified, utf32Be.Result.Status);
            Assert.Equal("utf-32BE:bom", utf32Be.Result.Encoding);
            Assert.Equal("w", utf32Be.Result.Text);

            var bomlessUtf16 = await ReadCase("Bomless16.cs", Encoding.Unicode.GetBytes("a\0"));
            Assert.Equal(SourceFileStatus.UnsupportedEncoding, bomlessUtf16.Result.Status);
            Assert.Equal("ambiguous_bomless_encoding", bomlessUtf16.Result.Reason);
            Assert.Null(bomlessUtf16.Result.Text);

            var invalidUtf8 = await ReadCase("Invalid8.cs", [0xc3, 0x28]);
            Assert.Equal(SourceFileStatus.UnsupportedEncoding, invalidUtf8.Result.Status);
            Assert.Equal("invalid_encoding", invalidUtf8.Result.Reason);

            var invalidUtf16 = await ReadCase("Invalid16.cs", [0xff, 0xfe, 0x41]);
            Assert.Equal(SourceFileStatus.UnsupportedEncoding, invalidUtf16.Result.Status);
            Assert.Equal("invalid_encoding", invalidUtf16.Result.Reason);

            var four = new byte[] { (byte)'a', (byte)'b', (byte)'c', (byte)'\n' };
            var exact = await ReadCase("Exact.cs", four, perFileLimit: 4, totalRemaining: 4);
            Assert.Equal(SourceFileStatus.Verified, exact.Result.Status);
            var tooLarge = await ReadCase("TooLarge.cs", four, perFileLimit: 3, totalRemaining: 10);
            Assert.Equal(SourceFileStatus.FileTooLarge, tooLarge.Result.Status);
            var budget = await ReadCase("Budget.cs", four, perFileLimit: 10, totalRemaining: 3);
            Assert.Equal(SourceFileStatus.BudgetExhausted, budget.Result.Status);
            var zeroFile = await ReadCase("ZeroFile.cs", four, perFileLimit: 0, totalRemaining: 10);
            Assert.Equal(SourceFileStatus.BudgetExhausted, zeroFile.Result.Status);
            var zeroTotal = await ReadCase("ZeroTotal.cs", four, perFileLimit: 10, totalRemaining: 0);
            Assert.Equal(SourceFileStatus.BudgetExhausted, zeroTotal.Result.Status);

            var invalidLanguage = await SourceSliceResolver.ReadVerifiedFileAsync(
                dir, "Exact.cs", "typescript", "penghou.hetu.csharp", Sha256(four), 4096, 4096, CancellationToken.None);
            Assert.Equal(SourceFileStatus.UnsupportedLocator, invalidLanguage.Status);
            var invalidPlugin = await SourceSliceResolver.ReadVerifiedFileAsync(
                dir, "Exact.cs", "csharp", "other.plugin", Sha256(four), 4096, 4096, CancellationToken.None);
            Assert.Equal(SourceFileStatus.UnsupportedLocator, invalidPlugin.Status);
            foreach (var badHash in new[] { "", "sha256:abc", "md5:0123", new string('a', 64) })
            {
                var identity = await SourceSliceResolver.ReadVerifiedFileAsync(
                    dir, "Exact.cs", "csharp", "penghou.hetu.csharp", badHash, 4096, 4096, CancellationToken.None);
                Assert.Equal(SourceFileStatus.UnsupportedSourceIdentity, identity.Status);
            }

            var lineBreakText = "aa\u0085bb\u2028cc\u2029dd";
            var lineBreakLines = SourceSliceResolver.BuildLines(lineBreakText);
            Assert.Equal(4, lineBreakLines.Count);
            var second = SourceSliceResolver.MapSpan(
                lineBreakText, lineBreakLines, new CodeLocation("x.cs", 2, 1, 2, 3), 0);
            Assert.True(second.Valid);
            Assert.Equal("bb", lineBreakText.Substring(second.StartOffset, second.EndOffset - second.StartOffset));
            var last = SourceSliceResolver.MapSpan(
                lineBreakText, lineBreakLines, new CodeLocation("x.cs", 4, 1, 4, 3), 0);
            Assert.True(last.Valid);
            Assert.Equal("dd", lineBreakText.Substring(last.StartOffset, last.EndOffset - last.StartOffset));
            Assert.Equal(2, SourceSliceResolver.BuildLines("a\n").Count);
            Assert.Single(SourceSliceResolver.BuildLines(""));

            var mapText = "abc\ndef";
            var mapLines = SourceSliceResolver.BuildLines(mapText);
            Assert.False(SourceSliceResolver.MapSpan(mapText, mapLines, new CodeLocation("x.cs", 1, 1, 3, 2), 0).Valid);
            Assert.False(SourceSliceResolver.MapSpan(mapText, mapLines, new CodeLocation("x.cs", 1, 5, 1, 5), 0).Valid);
            Assert.False(SourceSliceResolver.MapSpan(mapText, mapLines, new CodeLocation("x.cs", 1, 1, 1, 5), 0).Valid);
            var expanded = SourceSliceResolver.MapSpan(
                "x\ny\nz", SourceSliceResolver.BuildLines("x\ny\nz"),
                new CodeLocation("x.cs", 2, 1, 2, 2), 5);
            Assert.True(expanded.Valid);
            Assert.True(expanded.Expanded);
            Assert.Equal(1, expanded.StartLine);
            Assert.Equal(3, expanded.EndLine);
            Assert.Equal("x\ny\nz", "x\ny\nz".Substring(expanded.StartOffset, expanded.EndOffset - expanded.StartOffset));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Slicing_RelativePathValidationCoversAllAdversarialClasses()
    {
        foreach (var valid in new[] { "A.cs", "dir/Sub/File.cs", "a.b-c_d.cs" })
        {
            Assert.True(SourceSliceResolver.TryValidateRelativePath(valid, out var segments, out _));
            Assert.NotEmpty(segments);
        }
        var invalid = new[]
        {
            "", " ", "a//b.cs", "a/./b.cs", "a/../b.cs", "../a.cs", "./a.cs",
            "C:/a.cs", "/a.cs", "\\\\server\\share\\a.cs", "a\\b.cs", "a:b.cs",
            "CON.cs", "NUL", "COM1.txt", "LPT9.cs", "a.cs.", "a.cs ", "a*b.cs", "a?.cs",
            "a\u0001b.cs", "a\0b.cs", new string('a', 4097),
        };
        foreach (var path in invalid)
        {
            Assert.False(SourceSliceResolver.TryValidateRelativePath(path, out _, out var reason), path);
            Assert.False(string.IsNullOrWhiteSpace(reason), path);
        }
    }

    [Fact]
    public void Options_NormalizationDefaultsClampsAndRelationshipValidation()
    {
        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(null, false, false, false, out var defaults, out _));
        Assert.Equal(new[] { "callers", "callees" }, defaults.Relationships);
        Assert.True(defaults.IncludeSource);
        Assert.True(defaults.IncludeRelatedSource);
        Assert.Equal(4, defaults.MaxFiles);
        Assert.Equal(8, defaults.MaxSpans);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions(), false, true, false, out var legacyReference, out _));
        Assert.Equal(new[] { "references" }, legacyReference.Relationships);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions(), true, true, true, out var legacyAll, out _));
        Assert.Equal(new[] { "callers", "implementations", "references" }, legacyAll.Relationships);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions { Relationships = [] }, true, true, true, out var empty, out _));
        Assert.Empty(empty.Relationships!);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions { Relationships = [" CALLEES ", "callers", "callers", "tests"] },
            false, false, false, out var deduped, out _));
        Assert.Equal(new[] { "callers", "callees", "tests" }, deduped.Relationships);

        Assert.False(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions { Relationships = ["callers", "bogus"] },
            false, false, false, out _, out var error));
        Assert.Contains("bogus", error);
        Assert.False(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions { Relationships = [" "] },
            false, false, false, out _, out var blankError));
        Assert.Contains("empty", blankError);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions
            {
                MaxFiles = 0,
                MaxSpans = 999,
                MaxBytesPerFile = 1,
                MaxTotalReadBytes = 99_999_999,
                MaxResponseBytes = 1,
                MaxRelationships = 999,
                NeighbourLines = 99,
            }, false, false, false, out var clamped, out _));
        Assert.Equal(1, clamped.MaxFiles);
        Assert.Equal(32, clamped.MaxSpans);
        Assert.Equal(256, clamped.MaxBytesPerFile);
        Assert.Equal(4_194_304, clamped.MaxTotalReadBytes);
        Assert.Equal(2048, clamped.MaxResponseBytes);
        Assert.Equal(200, clamped.MaxRelationships);
        Assert.Equal(5, clamped.NeighbourLines);

        Assert.True(CompositeContextOptionsNormalizer.TryNormalize(
            new CompositeContextOptions
            {
                MaxFiles = -5,
                MaxSpans = -1,
                MaxBytesPerFile = -1,
                MaxTotalReadBytes = -1,
                MaxResponseBytes = -1,
                MaxRelationships = -1,
                NeighbourLines = -1,
            }, false, false, false, out var lowClamped, out _));
        Assert.Equal(1, lowClamped.MaxFiles);
        Assert.Equal(0, lowClamped.MaxSpans);
        Assert.Equal(256, lowClamped.MaxBytesPerFile);
        Assert.Equal(256, lowClamped.MaxTotalReadBytes);
        Assert.Equal(2048, lowClamped.MaxResponseBytes);
        Assert.Equal(0, lowClamped.MaxRelationships);
        Assert.Equal(0, lowClamped.NeighbourLines);
    }

    [Fact]
    public async Task ResponseBudget_NonOkEnvelopesBounded_AndCandidateTruncationFlagged()
    {
        var files = new Dictionary<string, byte[]>();
        for (int i = 0; i < 24; i++)
        {
            files[$"Dup{i:D2}.cs"] = Utf8(
                $"namespace Demo.Dup{i:D2};\npublic sealed class Dup{i:D2} {{ public int Same() => {i}; }}\n");
        }
        await using var repo = await Sccm01TestRepository.CreateAsync(files);

        var ambiguous = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Same",
            context = new { relationships = Array.Empty<string>() },
        });
        Assert.False(ambiguous.IsError);
        using (var doc = JsonDocument.Parse(ambiguous.Text))
        {
            var root = doc.RootElement;
            Assert.Equal("seed_ambiguous", root.GetProperty("status").GetString());
            Assert.Equal(20, root.GetProperty("seed").GetProperty("candidates").GetArrayLength());
            Assert.True(root.GetProperty("truncation").GetProperty("isTruncated").GetBoolean());
            Assert.True(root.GetProperty("truncation").GetProperty("hasMore").GetBoolean());
            Assert.Contains("candidate_limit", root.GetProperty("truncation").GetProperty("reasons")
                .EnumerateArray().Select(item => item.GetString()));
            Assert.Equal("partial", root.GetProperty("completeness").GetProperty("graph").GetString());
        }

        var ambiguousTight = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = "Same",
            context = new { relationships = Array.Empty<string>(), maxResponseBytes = 2048 },
        });
        Assert.True(Utf8(ambiguousTight.Text).Length <= 2048,
            $"ambiguous tight response was {Utf8(ambiguousTight.Text).Length} UTF-8 bytes");
        using (var doc = JsonDocument.Parse(ambiguousTight.Text))
        {
            var root = doc.RootElement;
            Assert.Equal("seed_ambiguous", root.GetProperty("status").GetString());
            Assert.True(root.GetProperty("truncation").GetProperty("isTruncated").GetBoolean());
            Assert.True(root.GetProperty("truncation").GetProperty("hasMore").GetBoolean());
            Assert.Contains("response_byte_limit", root.GetProperty("truncation").GetProperty("reasons")
                .EnumerateArray().Select(item => item.GetString()));
        }

        var longSeed = new string('X', 512);
        var notFound = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = longSeed,
            context = new { relationships = Array.Empty<string>(), maxResponseBytes = 2048 },
        });
        Assert.True(Utf8(notFound.Text).Length <= 2048,
            $"not-found tight response was {Utf8(notFound.Text).Length} UTF-8 bytes");
        using (var doc = JsonDocument.Parse(notFound.Text))
        {
            var root = doc.RootElement;
            Assert.Equal("seed_not_found", root.GetProperty("status").GetString());
            Assert.Equal(0, root.GetProperty("sources").GetArrayLength());
            Assert.True(root.GetProperty("seed").GetProperty("input").GetString()!.Length <= 512);
        }

        await Task.Delay(30);
        File.WriteAllBytes(Path.Combine(repo.RepoRoot, "Dup00.cs"), Utf8(
            "namespace Demo.Dup00;\npublic sealed class Dup00 { public int Same() => 999; }\n"));
        await Task.Delay(400);
        var refused = await InvokeAsync(repo.Registry, "explore", new
        {
            repositoryId = repo.RepositoryId,
            symbol = longSeed,
            freshnessPolicy = "require_current",
            context = new { relationships = Array.Empty<string>(), maxResponseBytes = 2048 },
        });
        Assert.True(Utf8(refused.Text).Length <= 2048,
            $"refusal tight response was {Utf8(refused.Text).Length} UTF-8 bytes");
        using (var doc = JsonDocument.Parse(refused.Text))
        {
            var root = doc.RootElement;
            Assert.Equal("refused", root.GetProperty("status").GetString());
            Assert.Equal(0, root.GetProperty("sources").GetArrayLength());
            Assert.True(root.GetProperty("truncation").GetProperty("isTruncated").GetBoolean());
        }

        var inner = new InMemoryCodeGraphStore();
        var wrapper = new FlippingPublicationStore(inner);
        await using (var raceRepo = await Sccm01TestRepository.CreateAsync(new Dictionary<string, byte[]>
        {
            ["Race.cs"] = Utf8("namespace Demo.Race;\npublic sealed class RaceType { public int Value() => 1; }\n"),
        }, wrapper))
        {
            wrapper.ResetAndFlipAfter(1);
            var changed = await InvokeAsync(raceRepo.Registry, "explore", new
            {
                repositoryId = raceRepo.RepositoryId,
                symbol = longSeed,
                context = new { relationships = Array.Empty<string>(), maxResponseBytes = 2048 },
            });
            Assert.True(Utf8(changed.Text).Length <= 2048,
                $"publication_changed tight response was {Utf8(changed.Text).Length} UTF-8 bytes");
            using var doc = JsonDocument.Parse(changed.Text);
            Assert.Equal("publication_changed", doc.RootElement.GetProperty("status").GetString());
            Assert.Equal(0, doc.RootElement.GetProperty("sources").GetArrayLength());
        }
    }

    private static JsonElement SingleSource((bool IsError, string Text) response)
    {
        using var doc = JsonDocument.Parse(response.Text);
        var root = doc.RootElement;
        Assert.Equal("ok", root.GetProperty("status").GetString());
        var sources = root.GetProperty("sources").EnumerateArray().ToArray();
        Assert.Single(sources);
        return sources[0].Clone();
    }

    private static byte[] Utf8(string text) => new UTF8Encoding(false).GetBytes(text);

    private static string Sha256(byte[] bytes) =>
        "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static bool TryCreateJunction(string link, string target)
    {
        try
        {
            var start = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(start);
            if (process is null)
                return false;
            process.WaitForExit(10_000);
            return process.HasExited && process.ExitCode == 0 && Directory.Exists(link);
        }
        catch
        {
            return false;
        }
    }

    [Fact]
    public async Task Portability_SymlinkedRoot_VerifiedSlicesAndDeniedExternalSymlinkEscape()
    {
        // Regression witness for the macOS opened-path/containment defect: the
        // authoritative post-open check compares the fully resolved opened-handle
        // path against the repository root. A root reached through a symlinked
        // path component must be compared in resolved form (macOS /var ->
        // /private/var previously failed closed as denied_path on every slice),
        // while a source file that is a symlink escaping the repository root must
        // remain denied.
        var sourceText = "namespace Demo.Sym;\n\npublic sealed class SymType\n{\n    public int Value() => 1;\n}\n";
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-sym-" + Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(baseDir);
        try
        {
            // Control: a normal (non-symlinked) root keeps producing verified slices.
            var normalRoot = Path.Combine(baseDir, "normal-repo");
            Directory.CreateDirectory(normalRoot);
            var normalFilePath = Path.Combine(normalRoot, "Sym.cs");
            File.WriteAllBytes(normalFilePath, Utf8(sourceText));
            var normal = await SourceSliceResolver.ReadVerifiedFileAsync(
                normalRoot,
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(File.ReadAllBytes(normalFilePath)),
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Verified, normal.Status);
            Assert.Equal(sourceText, normal.Text);

            // Symlink capability probe: unprivileged on Unix; Windows requires
            // symlink privilege. Where unavailable, the hosted macOS CI run and
            // the Unix executions of this suite witness the platform behavior;
            // record NOT RUN explicitly instead of passing vacuously.
            var realRoot = Path.Combine(baseDir, "real-repo");
            var linkRoot = Path.Combine(baseDir, "link-root");
            Directory.CreateDirectory(Path.Combine(realRoot, "repo"));
            var realFilePath = Path.Combine(realRoot, "repo", "Sym.cs");
            File.WriteAllBytes(realFilePath, Utf8(sourceText));
            try
            {
                Directory.CreateSymbolicLink(linkRoot, realRoot);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
            {
                output.WriteLine(
                    "NOT RUN: symlink creation unavailable on this host; the hosted macOS " +
                    "CI run and the Unix executions witness the symlinked-root behavior.");
                return;
            }

            // Canonicalization capability probe: the symlinked-root assertion
            // requires that link targets resolve reliably in this environment
            // (some hosts deny link-target queries on certain path locations).
            // Where they do not, record NOT RUN explicitly instead of asserting
            // an environment-dependent outcome.
            try
            {
                var probeTarget = Directory.ResolveLinkTarget(linkRoot, returnFinalTarget: true);
                if (probeTarget is null)
                {
                    output.WriteLine(
                        "NOT RUN: link-target resolution unavailable on this host; the hosted macOS " +
                        "CI run and the Unix executions witness the symlinked-root behavior.");
                    return;
                }
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException)
            {
                output.WriteLine(
                    "NOT RUN: link-target resolution denied on this host; the hosted macOS " +
                    "CI run and the Unix executions witness the symlinked-root behavior.");
                return;
            }

            // Symlinked repository root: the registered root reaches the files
            // through a symlinked path component. Before the fix the resolved
            // opened-handle path failed closed (denied_path) on macOS.
            var symlinked = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(linkRoot, "repo"),
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(File.ReadAllBytes(realFilePath)),
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Verified, symlinked.Status);
            Assert.Equal(sourceText, symlinked.Text);
            Assert.Equal(Sha256(File.ReadAllBytes(realFilePath)), symlinked.ContentHash);

            // Escape denial: a source file inside the repository root that is a
            // symlink to an existing target outside the root must remain denied;
            // the fix must not open a symlink-escape hole.
            var externalTarget = Path.Combine(baseDir, "external-target.cs");
            File.WriteAllText(externalTarget, "namespace Demo.Sym;\npublic sealed class EscapeType { public int E() => 2; }\n");
            File.CreateSymbolicLink(Path.Combine(realRoot, "repo", "Escape.cs"), externalTarget);
            var escape = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(linkRoot, "repo"),
                "Escape.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(File.ReadAllBytes(externalTarget)),
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.DeniedPath, escape.Status);
            Assert.Null(escape.Text);
        }
        finally
        {
            try
            {
                Directory.Delete(baseDir, true);
            }
            catch
            {
            }
        }
    }

    [Fact]
    public void MacOpenedPathParser_ExtractsVnodePathAndRejectsMalformedPayloads()
    {
        const int pathOffset = 176;
        const int pathMax = 1024;
        const int size = 1200;

        byte[] BufferWith(byte[] payload)
        {
            var buffer = new byte[size];
            Buffer.BlockCopy(payload, 0, buffer, pathOffset, payload.Length);
            return buffer;
        }

        var validText = "/private/var/folders/ab/repo/Target.cs";
        var valid = BufferWith(Encoding.UTF8.GetBytes(validText + "\0"));
        // The 176-byte prefix is opaque kernel statistics; the parser must not
        // interpret or require it beyond the fixed ABI offset.
        for (int i = 0; i < pathOffset; i++)
            valid[i] = (byte)(i * 7);
        Assert.True(SourceSliceResolver.TryExtractMacVnodePath(valid, out var parsed));
        Assert.Equal(validText, parsed);

        // Exact maximum length: 1023 path bytes + NUL within the 1024-byte field.
        var maxText = "/" + new string('a', 1022);
        Assert.Equal(pathMax - 1, maxText.Length);
        var max = BufferWith(Encoding.UTF8.GetBytes(maxText + "\0"));
        Assert.True(SourceSliceResolver.TryExtractMacVnodePath(max, out var parsedMax));
        Assert.Equal(maxText, parsedMax);

        var unicodeText = "/private/tmp/répo-✓/Target.cs";
        var unicode = BufferWith(Encoding.UTF8.GetBytes(unicodeText + "\0"));
        Assert.True(SourceSliceResolver.TryExtractMacVnodePath(unicode, out var parsedUnicode));
        Assert.Equal(unicodeText, parsedUnicode);

        // Wrong buffer size (null, truncated or oversized) fails closed.
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(null, out _));
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(new byte[size - 1], out _));
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(new byte[size + 1], out _));

        // Missing NUL terminator inside the path field fails closed.
        var unterminated = new byte[size];
        Array.Fill(unterminated, (byte)'x', pathOffset, pathMax);
        unterminated[pathOffset] = (byte)'/';
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(unterminated, out _));

        // Empty, relative and non-UTF-8 paths fail closed.
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(new byte[size], out _));
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(
            BufferWith(Encoding.UTF8.GetBytes("relative/Target.cs\0")), out _));
        Assert.False(SourceSliceResolver.TryExtractMacVnodePath(
            BufferWith(new byte[] { (byte)'/', 0xff, 0xfe, 0x00 }), out _));

        // Bytes after the terminator are ignored.
        var trailing = BufferWith(Encoding.UTF8.GetBytes(validText + "\0" + "trailing"));
        Assert.True(SourceSliceResolver.TryExtractMacVnodePath(trailing, out var parsedTrailing));
        Assert.Equal(validText, parsedTrailing);

        // The public-shaped path conversion rejects NULs and non-absolute values
        // through the same exact-size guard used for the kernel call result.
        var exactMin = BufferWith(Encoding.UTF8.GetBytes("/\0"));
        Assert.True(SourceSliceResolver.TryExtractMacVnodePath(exactMin, out var parsedRoot));
        Assert.Equal("/", parsedRoot);
    }

    [Fact]
    public async Task Portability_NestedAliasRoot_VerifiedSlicesAndDeniedOutsideTarget()
    {
        // Regression witness for the A4 residual: a trusted root reached through a
        // directory link whose recorded target itself traverses a further alias
        // component (the macOS production shape is a link target recorded under the
        // /var -> /private/var alias). The resolver must re-walk substituted target
        // ancestors so the canonical expected identity matches the opened vnode
        // path; a descendant link escaping the root must still be denied, and a
        // sibling prefix lookalike must not be selected.
        var sourceText = "namespace Demo.NestedAlias;\n\npublic sealed class NestedAliasType\n{\n    public int Value() => 7;\n}\n";
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-nested-" + Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(baseDir);
        try
        {
            // Capability probe: directory symlink creation must work unprivileged.
            var realDir = Path.Combine(baseDir, "real-dir");
            var aliasDir = Path.Combine(baseDir, "alias-dir");
            Directory.CreateDirectory(realDir);
            try
            {
                Directory.CreateSymbolicLink(aliasDir, baseDir);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
            {
                output.WriteLine(
                    "NOT RUN: directory symlink creation unavailable on this host; the hosted macOS " +
                    "CI run witnesses the nested-alias behavior.");
                return;
            }

            // Trusted root link whose recorded target traverses the alias component.
            var linkRoot = Path.Combine(baseDir, "link-root");
            Directory.CreateSymbolicLink(linkRoot, Path.Combine(aliasDir, "real-dir"));

            // Canonicalization capability probe (same contract as the A3 witness).
            try
            {
                var probeTarget = Directory.ResolveLinkTarget(linkRoot, returnFinalTarget: true);
                if (probeTarget is null)
                {
                    output.WriteLine(
                        "NOT RUN: link-target resolution unavailable on this host; the hosted macOS " +
                        "CI run witnesses the nested-alias behavior.");
                    return;
                }
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException)
            {
                output.WriteLine(
                    "NOT RUN: link-target resolution denied on this host; the hosted macOS " +
                    "CI run witnesses the nested-alias behavior.");
                return;
            }

            var realRepo = Path.Combine(realDir, "repo");
            Directory.CreateDirectory(realRepo);
            var realFilePath = Path.Combine(realRepo, "Sym.cs");
            File.WriteAllBytes(realFilePath, Utf8(sourceText));
            var sourceHash = Sha256(File.ReadAllBytes(realFilePath));

            // Legitimate nested-alias root: the substituted target's alias ancestor
            // must be re-canonicalized so the canonical identity matches the opened
            // vnode path. Before the fix this failed closed (denied_path).
            var nested = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(linkRoot, "repo"),
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                sourceHash,
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Verified, nested.Status);
            Assert.Equal(sourceText, nested.Text);
            Assert.Equal(sourceHash, nested.ContentHash);

            // Sibling prefix lookalike: a physically different directory whose name
            // shares a prefix with the real target must not be selected; the
            // resolved identity must still be the real in-root file.
            var lookalikeRepo = Path.Combine(baseDir, "real-dir-lookalike", "repo");
            Directory.CreateDirectory(lookalikeRepo);
            File.WriteAllText(Path.Combine(lookalikeRepo, "Sym.cs"),
                "namespace Demo.NestedAlias;\npublic sealed class NestedAliasType\n{\n    public int Value() => 999;\n}\n");
            var again = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(linkRoot, "repo"),
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                sourceHash,
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.Verified, again.Status);
            Assert.Contains("=> 7;", again.Text);

            // Escape denial through the same nested-alias topology: a source file
            // inside the root that is a symlink to an existing outside-root object
            // must remain denied.
            var externalTarget = Path.Combine(baseDir, "external-target.cs");
            File.WriteAllText(externalTarget,
                "namespace Demo.NestedAlias;\npublic sealed class EscapeType { public int E() => 2; }\n");
            try
            {
                File.CreateSymbolicLink(Path.Combine(realRepo, "Escape.cs"), externalTarget);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
            {
                output.WriteLine("NOT RUN: file symlink creation unavailable on this host for the escape case.");
                return;
            }
            var escape = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(linkRoot, "repo"),
                "Escape.cs",
                "csharp",
                "penghou.hetu.csharp",
                Sha256(File.ReadAllBytes(externalTarget)),
                4096,
                4096,
                CancellationToken.None);
            Assert.Equal(SourceFileStatus.DeniedPath, escape.Status);
            Assert.Null(escape.Text);
        }
        finally
        {
            try
            {
                Directory.Delete(baseDir, true);
            }
            catch
            {
            }
        }
    }

    [Fact]
    public async Task Portability_LinkCyclesAndBoundedExpansion_FailClosed()
    {
        // Regression witnesses for bounded physical canonicalization: cyclic and
        // pathologically expanding directory-link chains must fail closed without
        // hanging, never accepting the unresolved lexical input and never reading
        // outside the intended containment.
        var sourceText = "namespace Demo.Bounded;\npublic sealed class BoundedType { public int Value() => 1; }\n";
        var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-bounded-" + Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(baseDir);
        try
        {
            // Capability probe: directory symlink creation must work unprivileged.
            var probeTarget = Path.Combine(baseDir, "probe-target");
            Directory.CreateDirectory(probeTarget);
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(baseDir, "probe-link"), probeTarget);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
            {
                output.WriteLine(
                    "NOT RUN: directory symlink creation unavailable on this host; the hosted macOS " +
                    "CI run witnesses the cycle/expansion behavior.");
                return;
            }

            var realDir = Path.Combine(baseDir, "real-dir");
            Directory.CreateDirectory(Path.Combine(realDir, "repo"));
            var realFilePath = Path.Combine(realDir, "repo", "Sym.cs");
            File.WriteAllBytes(realFilePath, Utf8(sourceText));
            var sourceHash = Sha256(File.ReadAllBytes(realFilePath));

            // Mutual cycle: two directory links pointing at each other. Resolution
            // cannot complete; the read must fail closed (DeniedPath/Missing) and
            // must not hang or return source text.
            var mutualA = Path.Combine(baseDir, "mutual-a");
            var mutualB = Path.Combine(baseDir, "mutual-b");
            Directory.CreateSymbolicLink(mutualA, mutualB);
            Directory.CreateSymbolicLink(mutualB, mutualA);
            var mutual = await SourceSliceResolver.ReadVerifiedFileAsync(
                mutualA,
                "repo",
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                sourceHash,
                4096,
                4096,
                CancellationToken.None);
            Assert.True(
                mutual.Status is SourceFileStatus.DeniedPath or SourceFileStatus.Missing,
                $"mutual cycle unexpectedly returned {mutual.Status}");
            Assert.Null(mutual.Text);

            // Self-link: a directory link pointing at itself fails closed likewise.
            // Creation of a self-referential link is platform-dependent; where the
            // host refuses it, record NOT RUN instead of failing the witness.
            var selfLink = Path.Combine(baseDir, "self-link");
            try
            {
                Directory.CreateSymbolicLink(selfLink, selfLink);
                var self = await SourceSliceResolver.ReadVerifiedFileAsync(
                    selfLink,
                    "repo",
                    "Sym.cs",
                    "csharp",
                    "penghou.hetu.csharp",
                    sourceHash,
                    4096,
                    4096,
                    CancellationToken.None);
                Assert.True(
                    self.Status is SourceFileStatus.DeniedPath or SourceFileStatus.Missing,
                    $"self link unexpectedly returned {self.Status}");
                Assert.Null(self.Text);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
            {
                output.WriteLine("NOT RUN: self-link creation unavailable on this host.");
            }

            // Bounded expansion: a finite but pathological chain of directory links
            // longer than the shared expansion guard must fail closed, never hang and
            // never accept the unresolved input. Whether the resolver's expansion
            // guard (DeniedPath) or the host's own symlink-indirection limit (Missing)
            // is the deciding boundary depends on the platform; both outcomes are
            // fail-closed and the witness only requires one of them. A shorter
            // legitimate chain (the nested-alias witness above) is NOT rejected merely
            // for revisiting component names, so the bound sits above legitimate use.
            var previous = Path.Combine(baseDir, "chain-00");
            for (int i = 0; i < 20; i++)
            {
                var next = i == 19
                    ? realDir
                    : Path.Combine(baseDir, $"chain-{i + 1:00}");
                Directory.CreateSymbolicLink(previous, next);
                previous = next;
            }
            var exhausted = await SourceSliceResolver.ReadVerifiedFileAsync(
                Path.Combine(baseDir, "chain-00"),
                "repo",
                "Sym.cs",
                "csharp",
                "penghou.hetu.csharp",
                sourceHash,
                4096,
                4096,
                CancellationToken.None);
            Assert.True(
                exhausted.Status is SourceFileStatus.DeniedPath or SourceFileStatus.Missing,
                $"bounded-expansion chain unexpectedly returned {exhausted.Status}");
            Assert.Null(exhausted.Text);
        }
        finally
        {
            try
            {
                Directory.Delete(baseDir, true);
            }
            catch
            {
            }
        }
    }

    private sealed class Sccm01TestRepository : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly ISemanticService _semantic;

        private Sccm01TestRepository(
            ServiceProvider provider,
            ISemanticService semantic,
            ToolRegistry registry,
            string baseDir,
            string repoRoot,
            string repositoryId)
        {
            _provider = provider;
            _semantic = semantic;
            Registry = registry;
            BaseDir = baseDir;
            RepoRoot = repoRoot;
            RepositoryId = repositoryId;
        }

        internal ToolRegistry Registry { get; }
        internal string BaseDir { get; }
        internal string RepoRoot { get; }
        internal string RepositoryId { get; }

        internal static async Task<Sccm01TestRepository> CreateAsync(
            IReadOnlyDictionary<string, byte[]> files,
            ICodeGraphStore? store = null,
            string? repoId = null)
        {
            var baseDir = Path.Combine(Path.GetTempPath(), "andirit-sccm-" + Guid.NewGuid().ToString("N")[..10]);
            var repoRoot = Path.Combine(baseDir, "repo");
            Directory.CreateDirectory(repoRoot);
            foreach (var pair in files)
            {
                var path = Path.Combine(repoRoot, pair.Key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, pair.Value);
            }

            var services = new ServiceCollection();
            services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
            services.AddSingleton(_ =>
            {
                var builder = AndiritHostFactory.CreateBuilder();
                if (store is not null)
                    builder.UseStore(store);
                return builder.Build();
            });
            services.AddSingleton<IRefreshCoordinator>(sp =>
                new RefreshCoordinator(sp.GetRequiredService<AndiritHost>(), timeProvider: TimeProvider.System));
            services.AddSingleton<ISemanticService, SemanticService>();
            services.AddSingleton<ILogger>(sp =>
                sp.GetRequiredService<ILoggerFactory>().CreateLogger("Sccm01Test"));
            services.AddAndiritMcpTools();
            services.AddSingleton(new ActivitySource("Andirit.Mcp.Test"));
            var provider = services.BuildServiceProvider();
            var registry = provider.GetRequiredService<ToolRegistry>();
            var semantic = provider.GetRequiredService<ISemanticService>();
            var id = repoId ?? "sccm:" + Guid.NewGuid().ToString("N")[..8];
            var descriptor = new CodeRepositoryDescriptor(new CodeRepositoryId(id), repoRoot, null);
            await semantic.RegisterRepositoryAsync(descriptor, CancellationToken.None);
            return new Sccm01TestRepository(provider, semantic, registry, baseDir, repoRoot, id);
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await _semantic.UnregisterRepositoryAsync(RepositoryId, CancellationToken.None);
            }
            catch
            {
            }
            await _provider.DisposeAsync();
            try
            {
                Directory.Delete(BaseDir, true);
            }
            catch
            {
            }
        }
    }

    private sealed class FlippingPublicationStore(ICodeGraphStore inner) : ICodeGraphStore
    {
        private readonly ICodeGraphStore _inner = inner;
        private readonly object _gate = new();
        private int? _flipAfter;
        private int _publicationCalls;

        internal void ResetAndFlipAfter(int publicationCallsBeforeFlip)
        {
            lock (_gate)
            {
                _publicationCalls = 0;
                _flipAfter = publicationCallsBeforeFlip;
            }
        }

        public ValueTask<CodeGraphPublication?> GetLatestPublicationAsync(
            CodeRepositoryId repositoryId,
            CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                _publicationCalls++;
                if (_flipAfter is { } flipAfter && _publicationCalls > flipAfter)
                {
                    return new(new CodeGraphPublication(
                        repositoryId,
                        new CodeIndexRunId("run:flipped-publication"),
                        null,
                        false,
                        new CodeIndexIdentity("flipped-index-identity")));
                }
            }
            return _inner.GetLatestPublicationAsync(repositoryId, cancellationToken);
        }

        public ValueTask UpsertRepositoryAsync(CodeRepositoryManifest repository, CancellationToken cancellationToken = default) =>
            _inner.UpsertRepositoryAsync(repository, cancellationToken);
        public ValueTask<CodeRepositoryManifest?> GetRepositoryAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
            _inner.GetRepositoryAsync(repositoryId, cancellationToken);
        public ValueTask StoreIndexRunAsync(CodeIndexRunManifest run, CancellationToken cancellationToken = default) =>
            _inner.StoreIndexRunAsync(run, cancellationToken);
        public ValueTask<CodeIndexRunManifest?> GetIndexRunAsync(CodeRepositoryId repositoryId, CodeIndexRunId runId, CancellationToken cancellationToken = default) =>
            _inner.GetIndexRunAsync(repositoryId, runId, cancellationToken);
        public ValueTask CompleteIndexRunAsync(CodeIndexRunManifest completedRun, CodeRepositoryIndexState state, CancellationToken cancellationToken = default) =>
            _inner.CompleteIndexRunAsync(completedRun, state, cancellationToken);
        public ValueTask<CodeRepositoryIndexState?> GetLatestIndexStateAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
            _inner.GetLatestIndexStateAsync(repositoryId, cancellationToken);
        public ValueTask StageIndexUnitAsync(CodeIndexUnitReplacement replacement, CancellationToken cancellationToken = default) =>
            _inner.StageIndexUnitAsync(replacement, cancellationToken);
        public ValueTask StageIndexUnitDeletionAsync(CodeRepositoryId repositoryId, CodeIndexRunId indexRunId, CodePluginId pluginId, CodeIndexUnitId indexUnitId, CancellationToken cancellationToken = default) =>
            _inner.StageIndexUnitDeletionAsync(repositoryId, indexRunId, pluginId, indexUnitId, cancellationToken);
        public ValueTask<IReadOnlyList<CodeIndexUnitReplacement>> GetPublishedUnitsAsync(CodeRepositoryId repositoryId, CancellationToken cancellationToken = default) =>
            _inner.GetPublishedUnitsAsync(repositoryId, cancellationToken);
        public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphNode>>?> FindNodesByQualifiedNameWithProvenanceAsync(CodeRepositoryId repositoryId, string qualifiedName, CancellationToken cancellationToken = default) =>
            _inner.FindNodesByQualifiedNameWithProvenanceAsync(repositoryId, qualifiedName, cancellationToken);
        public ValueTask<CodeGraphQueryEnvelope<CodeGraphTraversalResult>?> TraverseWithProvenanceAsync(CodeRepositoryId repositoryId, CodeGraphTraversalQuery query, CancellationToken cancellationToken = default) =>
            _inner.TraverseWithProvenanceAsync(repositoryId, query, cancellationToken);
        public ValueTask<CodeGraphQueryEnvelope<IReadOnlyList<CodeGraphDeclaration>>?> GetDeclarationsWithProvenanceAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
            _inner.GetDeclarationsWithProvenanceAsync(repositoryId, symbolId, cancellationToken);
        public ValueTask<CodeGraphNode?> GetNodeAsync(CodeRepositoryId repositoryId, CodeNodeId nodeId, CancellationToken cancellationToken = default) =>
            _inner.GetNodeAsync(repositoryId, nodeId, cancellationToken);
        public ValueTask<CodeGraphNode?> FindSymbolAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
            _inner.FindSymbolAsync(repositoryId, symbolId, cancellationToken);
        public ValueTask<IReadOnlyList<CodeGraphNode>> FindNodesByQualifiedNameAsync(CodeRepositoryId repositoryId, string qualifiedName, CancellationToken cancellationToken = default) =>
            _inner.FindNodesByQualifiedNameAsync(repositoryId, qualifiedName, cancellationToken);
        public ValueTask<CodeNamePatternResult> FindNodesByNamePatternAsync(CodeRepositoryId repositoryId, string pattern, int maxResults = CodeNamePatternResult.DefaultMaxResults, CancellationToken cancellationToken = default) =>
            _inner.FindNodesByNamePatternAsync(repositoryId, pattern, maxResults, cancellationToken);
        public ValueTask<IReadOnlyList<CodeGraphDeclaration>> GetDeclarationsAsync(CodeRepositoryId repositoryId, CodeSymbolId symbolId, CancellationToken cancellationToken = default) =>
            _inner.GetDeclarationsAsync(repositoryId, symbolId, cancellationToken);
        public ValueTask<CodeGraphTraversalResult> TraverseAsync(CodeRepositoryId repositoryId, CodeGraphTraversalQuery query, CancellationToken cancellationToken = default) =>
            _inner.TraverseAsync(repositoryId, query, cancellationToken);
    }
}
