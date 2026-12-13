using Andirit.Verse;

namespace Andirit.Refresh.Tests;

/// <summary>
/// DEF-H03-E core witnesses â€” the invariant "a graph must not be certified as
/// current when its relevant source analysis is incomplete".
///
/// The Verse plugin is used because its warning codes are the controllable,
/// provider-authentic channel for partial analysis (verse.syntax.unsupported /
/// verse.scope.incomplete), established empirically in the predecessor
/// commissions. Expected values derive from the fixture source text and the
/// invariant â€” not from observing the implementation.
/// </summary>
public sealed class FreshnessAnalysisCompletenessWitnesses : IDisposable
{
    // Valid Verse module. Blank lines between module members are required by
    // the grammar; their absence is itself a partial-parse trigger (established).
    private const string ValidModule = """
        Arena<public> := module:
            Counter := class:
                var Total:int = 0

            ScoreView := interface:
                Read<public>(Value:int):int
        """;

    // Appended outside the module block: the provider flags it as unsupported
    // syntax and reports its coverage as partial.
    private const string InvalidAppend = "Broken := class: var Z:int = 0\n";

    private readonly TemporaryRepository _repository = new("analysis-completeness");
    private readonly InMemoryCodeGraphStore _store = new();
    private readonly AndiritHost _host;
    private readonly RefreshCoordinator _coordinator;
    private readonly CodeRepositoryDescriptor _descriptor;

    public FreshnessAnalysisCompletenessWitnesses()
    {
        _repository.Write("arena.verse", ValidModule);
        _host = new AndiritHostBuilder()
            .AddPlugin(new VerseCodeGraphPlugin())
            .UseStore(_store)
            .Build();
        _coordinator = new RefreshCoordinator(_host, timeProvider: TimeProvider.System);
        _descriptor = new(new CodeRepositoryId("repo:completeness"), _repository.Root);
    }

    public void Dispose()
    {
        _coordinator.Dispose();
        _repository.Dispose();
    }

    private async Task<RepositoryFreshnessSnapshot> RefreshAsync() =>
        await _coordinator.RefreshNowAsync(_descriptor.Id);

    private async Task<CodeFreshnessResult> CheckAsync() =>
        await _host.CheckFreshnessAsync(_descriptor);

    /// <summary>CC-W01 â€” complete-to-partial: an incomplete re-analysis must not
    /// be certified as current, and the last usable graph stays available.</summary>
    [Fact]
    public async Task CC_W01_CompleteToPartial_NeverCertifiedCurrent()
    {
        var registered = await _coordinator.RegisterRepositoryAsync(_descriptor);
        Assert.Equal(RepositoryRefreshState.Current, registered.State);

        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);

        var afterPartial = await RefreshAsync();

        Assert.NotEqual(RepositoryRefreshState.Current, afterPartial.State);
        Assert.NotNull(afterPartial.LastObservation);
        Assert.True(afterPartial.LastObservation!.AnalysisIncomplete,
            "the observation must flag the incomplete analysis");
        // last usable graph retained
        Assert.NotNull(afterPartial.Publication);
    }

    /// <summary>CC-W02 â€” partial-to-complete recovery.</summary>
    [Fact]
    public async Task CC_W02_PartialToComplete_RecoversToCurrent()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        var partial = await RefreshAsync();
        Assert.NotEqual(RepositoryRefreshState.Current, partial.State);

        _repository.Write("arena.verse", ValidModule);

        var recovered = await RefreshAsync();
        Assert.Equal(RepositoryRefreshState.Current, recovered.State);
        Assert.False(recovered.LastObservation!.AnalysisIncomplete);
    }

    /// <summary>CC-W03 â€” the core freshness check itself reports the incomplete
    /// analysis distinctly (neither Fresh nor a source-change claim).</summary>
    [Fact]
    public async Task CC_W03_UnsupportedSyntax_FreshnessReportsIncompleteAnalysis()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        await RefreshAsync();

        var check = await CheckAsync();

        Assert.Equal(CodeFreshnessStatus.IncompleteAnalysis, check.Status);
        Assert.False(check.AnalysisComplete);
    }

    /// <summary>CC-W04 â€” removing the unsupported syntax restores a complete
    /// certification.</summary>
    [Fact]
    public async Task CC_W04_UnsupportedSyntaxRemoved_FreshReturnsComplete()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        await RefreshAsync();
        _repository.Write("arena.verse", ValidModule);
        await RefreshAsync();

        var check = await CheckAsync();

        Assert.Equal(CodeFreshnessStatus.Fresh, check.Status);
        Assert.True(check.AnalysisComplete);
    }

    /// <summary>CC-W05 â€” provider unavailability: a failing plugin must prevent
    /// any current certification; recovery restores it.</summary>
    [Fact]
    public async Task CC_W05_ProviderUnavailable_NoCurrentCertification_ThenRecovery()
    {
        var failing = new FailingPlugin();
        var good = new VerseCodeGraphPlugin();
        _repository.Write("arena.verse", ValidModule);
        await using var host = new AndiritHostBuilder()
            .AddPlugin(failing)
            .UseStore(_store)
            .Build();
        await using var coordinator = new RefreshCoordinator(host, timeProvider: TimeProvider.System);

        var failed = await coordinator.RegisterRepositoryAsync(_descriptor);

        Assert.NotEqual(RepositoryRefreshState.Current, failed.State);

        // recover: replace the unavailable provider with a working one
        failing.Disabled = true;
        await using var host2 = new AndiritHostBuilder()
            .AddPlugin(failing)
            .AddPlugin(good)
            .UseStore(_store)
            .Build();
        await using var coordinator2 = new RefreshCoordinator(host2, timeProvider: TimeProvider.System);
        var recovered = await coordinator2.RegisterRepositoryAsync(_descriptor);

        Assert.Equal(RepositoryRefreshState.Current, recovered.State);
    }

    /// <summary>CC-W06 â€” repeated reconciliation of unchanged incomplete source
    /// must never certify current, and must not silently reset the baseline.</summary>
    [Fact]
    public async Task CC_W06_RepeatedReconciliation_NeverFlipsToCurrent()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        var first = await RefreshAsync();
        var firstWarnings = first.LastObservation!.AnalysisIncomplete;
        Assert.True(firstWarnings);

        for (var i = 0; i < 3; i++)
        {
            var again = await RefreshAsync();
            Assert.True(again.LastObservation!.AnalysisIncomplete,
                $"cycle {i + 2} flipped an incomplete analysis to complete");
            Assert.NotEqual(RepositoryRefreshState.Current, again.State);
        }

        var state = await _store.GetLatestIndexStateAsync(_descriptor.Id);
        Assert.NotNull(state);
        Assert.False(state!.AnalysisComplete);
        Assert.Contains(state.AnalysisWarningCodes, c => c.StartsWith("verse.", StringComparison.Ordinal));
    }

    /// <summary>CC-W07 â€” the incomplete signal survives persistence/restoration:
    /// a fresh coordinator over the same store must still refuse Current.</summary>
    [Fact]
    public async Task CC_W07_PersistedIncompleteState_RestoresAsIncomplete()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        await RefreshAsync();

        var persisted = await _store.GetLatestIndexStateAsync(_descriptor.Id);
        Assert.NotNull(persisted);
        Assert.False(persisted!.AnalysisComplete);

        // "restoration": a new host/coordinator over the same persisted store
        await using var restoredHost = new AndiritHostBuilder()
            .AddPlugin(new VerseCodeGraphPlugin())
            .UseStore(_store)
            .Build();
        await using var restored = new RefreshCoordinator(restoredHost, timeProvider: TimeProvider.System);

        var check = await restoredHost.CheckFreshnessAsync(_descriptor);

        Assert.Equal(CodeFreshnessStatus.IncompleteAnalysis, check.Status);
    }

    /// <summary>CC-W08 â€” cross-consumer consistency: the coordinator snapshot and
    /// the core freshness API must agree about completeness.</summary>
    [Fact]
    public async Task CC_W08_CoreAndCoordinatorAgree_OnIncompleteState()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);
        _repository.AtomicReplace("arena.verse", ValidModule + InvalidAppend);
        var snapshot = await RefreshAsync();
        var check = await CheckAsync();

        Assert.Equal(check.AnalysisComplete, !snapshot.LastObservation!.AnalysisIncomplete);
        Assert.Equal(check.Status == CodeFreshnessStatus.IncompleteAnalysis,
            snapshot.State != RepositoryRefreshState.Current);
    }

    /// <summary>CC-W09 â€” a complete analysis is certified current (the control
    /// that proves the witnesses are not vacuously passing).</summary>
    [Fact]
    public async Task CC_W09_CompleteAnalysis_IsCertifiedCurrent()
    {
        var registered = await _coordinator.RegisterRepositoryAsync(_descriptor);

        Assert.Equal(RepositoryRefreshState.Current, registered.State);
        Assert.False(registered.LastObservation!.AnalysisIncomplete);
        var check = await CheckAsync();
        Assert.Equal(CodeFreshnessStatus.Fresh, check.Status);
        Assert.True(check.AnalysisComplete);
    }

    /// <summary>CC-W10 â€” a source change is still reported as Stale (not folded
    /// into the incomplete state): the two conditions stay distinguishable.</summary>
    [Fact]
    public async Task CC_W10_RealSourceChange_IsStale_DistinctFromIncomplete()
    {
        await _coordinator.RegisterRepositoryAsync(_descriptor);

        _repository.Write("arena.verse", ValidModule.Replace("var Total:int = 0", "var Amount:int = 0"));
        var check = await CheckAsync();

        Assert.Equal(CodeFreshnessStatus.Stale, check.Status);
        Assert.True(check.ChangedCount > 0);

        var refreshed = await RefreshAsync();
        Assert.Equal(RepositoryRefreshState.Current, refreshed.State);
        Assert.False(refreshed.LastObservation!.AnalysisIncomplete);
    }

    private sealed class FailingPlugin : ICodeGraphPlugin, IDisposable
    {
        public bool Disabled { get; set; }

        public CodePluginId Id { get; } = new("test.unavailable");
        public string Version => "1.0.0";
        public string Language => "test";
        public IReadOnlyCollection<string> FileExtensions => new[] { ".verse" };
        public CodeGraphCapabilities Capabilities => new();

        public bool CanHandle(string path) => !Disabled && path.EndsWith(".verse", StringComparison.Ordinal);

        public ValueTask<ICodeGraphExtractionSession> CreateSessionAsync(
            CodeGraphPluginContext context, CancellationToken cancellationToken = default) =>
            new(new FailingSession());

        public void Dispose() { }

        private sealed class FailingSession : ICodeGraphExtractionSession
        {
            public ValueTask<CodeGraphExtractionResult> ExtractAsync(
                ICodeGraphSink sink, CancellationToken cancellationToken = default) =>
                throw new InvalidOperationException("provider unavailable (injected)");

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}


