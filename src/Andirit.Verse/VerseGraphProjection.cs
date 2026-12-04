namespace Andirit.Verse;

internal sealed class VerseGraphProjection(CodeRepositoryId repository, VerseCodeGraphPlugin plugin, CancellationToken cancellationToken)
{
    private static readonly CodeNodeKind SiteKind = new("verse-declaration-site");
    private static readonly CodeNodeKind DiagnosticKind = new("verse-diagnostic");
    private static readonly CodeNodeKind ImportKind = new("verse-import-path");
    private static readonly CodeNodeKind InvocationKind = new("verse-invocation-name");
    private static readonly CodeNodeKind MentionKind = new("verse-mentioned-name");
    private static readonly CodeEdgeKind MentionEdge = new("verse-mentions-name");
    private readonly Dictionary<CodeNodeId, CodeGraphNode> _nodes = [];
    private readonly Dictionary<CodeDeclarationId, CodeGraphDeclaration> _declarations = [];
    private readonly Dictionary<CodeEdgeId, CodeGraphEdge> _edges = [];
    private readonly Dictionary<string, CodeNodeId> _modules = new(StringComparer.Ordinal);
    private readonly Dictionary<VerseDeclaration, CodeNodeId> _anchors = [];
    private readonly Dictionary<VerseDeclaration, bool> _stable = [];
    private readonly HashSet<string> _unknownScopes = new(StringComparer.Ordinal);
    private CodeNodeId _project = null!;

    public void Build(IReadOnlyList<VerseSource> files)
    {
        _project = NodeKey("project", "");
        var facts = new List<(VerseSource File, VerseDeclaration Declaration)>();
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var scope in file.UnknownScopes)
                _unknownScopes.Add(VerseIdentity.Scope(repository.Value, file.ModulePath, scope));
            facts.AddRange(file.Declarations.Select(declaration => (file, declaration)));
            if (facts.Count > VerseLimits.Facts)
                throw new InvalidOperationException("Verse declaration limit exceeded.");
            CreateFileScope(file);
        }
        var groupCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bucket = Bucket(fact.File, fact.Declaration);
            groupCounts[bucket] = groupCounts.GetValueOrDefault(bucket) + 1;
        }
        // The parser emits parents before children. Establish all scope identities
        // before any source-use edge chooses an anchor.
        foreach (var fact in facts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProjectDeclaration(fact.File, fact.Declaration, groupCounts[Bucket(fact.File, fact.Declaration)]);
        }
        var remainingDiagnostics = VerseLimits.Diagnostics;
        var suppressed = 0;
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var use in file.Uses)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProjectUse(file, use);
            }
            var unique = file.Diagnostics.Distinct().OrderBy(item => item.Span.Start)
                .ThenBy(item => item.Span.End).ThenBy(item => item.Code, StringComparer.Ordinal).ToArray();
            var admitted = Math.Min(remainingDiagnostics, unique.Length);
            remainingDiagnostics -= admitted;
            var omitted = file.SuppressedDiagnostics + unique.Length - admitted;
            suppressed += omitted;
            foreach (var diagnostic in unique.Take(admitted))
                ProjectDiagnostic(file, diagnostic);
            AddNode(new(FileKey(file), CodeNodeKinds.File, file.Path, properties: Properties(
                (CodePropertyKeys.ContentHash, new CodeTextProperty(file.Hash)),
                ("verse.coverage", new CodeTextProperty(FileState(file))),
                ("verse.diagnostics-omitted", new CodeIntegerProperty(omitted)))));
        }
        AddNode(new(_project, CodeNodeKinds.Project, "Verse source scope", properties: Properties(
            ("verse.coverage", new CodeTextProperty(files.Any(file => file.Partial) ? "partial" : "supported-syntax")),
            ("verse.diagnostics-omitted", new CodeIntegerProperty(suppressed)))));
        ValidateEdges();
    }

    private static string FileState(VerseSource file) =>
        file.Unavailable ? "unavailable" : file.Partial ? "partial" : "supported-syntax";

    private void CreateFileScope(VerseSource file)
    {
        var parent = _project;
        var path = "";
        var segments = file.ModulePath.Length == 0 ? Array.Empty<string>() : file.ModulePath.Split('/');
        for (var index = -1; index < segments.Length; index++)
        {
            var segment = index == -1 ? "" : segments[index];
            path = index < 0 ? "" : path.Length == 0 ? segment : path + "/" + segment;
            if (!_modules.TryGetValue(path, out var module))
            {
                module = NodeKey("directory-module", path);
                _modules.Add(path, module);
                AddNode(new(module, CodeNodeKinds.Namespace, path.Length == 0 ? "(root)" : segment,
                    properties: Properties(("verse.implicit-module", new CodeTextProperty(path)))));
                Edge(CodeEdgeKinds.Contains, parent, module);
            }
            parent = module;
        }
        Edge(CodeEdgeKinds.Contains, parent, FileKey(file));
    }

    private void ProjectDeclaration(VerseSource file, VerseDeclaration declaration, int count)
    {
        var parentTrusted = declaration.Owner is null || _stable[declaration.Owner];
        var ambiguous = count > 1 || CollidesWithDirectory(file, declaration);
        var unknown = _unknownScopes.Contains(VerseIdentity.Scope(repository.Value, file.ModulePath, declaration.Owner));
        var stable = declaration.KeyEligible && parentTrusted && !ambiguous && !unknown;
        _stable.Add(declaration, stable);

        if (ambiguous)
            file.Report("verse.identity.ambiguous", declaration.Span);
        else if (!parentTrusted || unknown)
            file.Report("verse.scope.incomplete", declaration.Span);

        var symbol = stable ? VerseIdentity.Symbol(repository.Value, file.ModulePath, declaration) : null;
        var site = VerseIdentity.Site(repository.Value, file.Path, symbol?.Value ?? declaration.Kind + ":" + declaration.Name,
            "declaration", declaration.Span);
        var node = new CodeNodeId(symbol is null
            ? VerseIdentity.Key("verse-node-v1", repository.Value, "unkeyed", site)
            : VerseIdentity.Key("verse-node-v1", repository.Value, "symbol", symbol.Value));
        _anchors.Add(declaration, node);
        var location = file.Location(declaration.Span);
        var properties = Properties((CodePropertyKeys.SymbolKind, new CodeTextProperty(declaration.Kind)),
            ("verse.written-specifiers", new CodeTextListProperty(declaration.Tags)),
            ("verse.written-type", new CodeTextProperty(declaration.WrittenType ?? "")),
            ("verse.written-signature", new CodeTextProperty(declaration.WrittenSignature ?? "")),
            ("verse.mutable", new CodeBooleanProperty(declaration.Mutable)));
        var qualified = Qualified(file, declaration);
        var owner = declaration.Owner is null ? _modules[file.ModulePath] : _anchors[declaration.Owner];
        if (symbol is not null)
        {
            AddNode(new(node, GraphKind(declaration.Kind), declaration.Name, qualified, symbol, properties));
            Limit();
            var declarationId = new CodeDeclarationId(VerseIdentity.Key("verse-declaration-v1", repository.Value, site));
            _declarations.Add(declarationId, new(declarationId, symbol, node, location));
            Edge(CodeEdgeKinds.Declares, FileKey(file), node, site, location);
        }
        else
        {
            AddLocation(properties, location);
            properties.Add("verse.identity-status", new CodeTextProperty(ambiguous ? "ambiguous" :
                parentTrusted && !unknown ? "unsupported" : "incomplete-scope"));
            AddNode(new(node, SiteKind, declaration.Name, qualified, properties: properties));
        }
        Edge(CodeEdgeKinds.Contains, owner, node, location: location);
        if (symbol is null)
            Edge(CodeEdgeKinds.Contains, FileKey(file), node, location: location);
    }

    private bool CollidesWithDirectory(VerseSource file, VerseDeclaration declaration)
    {
        if (declaration.Kind != "module")
            return false;
        var names = new Stack<string>();
        for (var parent = declaration.Owner; parent is not null; parent = parent.Owner)
        {
            if (parent.Kind != "module")
                return false;
            names.Push(parent.Name);
        }
        var path = string.Join('/', new[] { file.ModulePath }.Concat(names).Append(declaration.Name).Where(x => x.Length != 0));
        return _modules.ContainsKey(path);
    }

    private static string Qualified(VerseSource file, VerseDeclaration declaration)
    {
        var names = new Stack<string>();
        for (var item = declaration; item is not null; item = item.Owner)
            names.Push(item.Name);
        return "/" + file.ModulePath + "::" + string.Join('.', names);
    }

    private void ProjectUse(VerseSource file, VerseUse use)
    {
        var (nodeKind, edgeKind) = use.Role switch
        {
            "import" => (ImportKind, CodeEdgeKinds.Imports),
            "invoke" => (InvocationKind, CodeEdgeKinds.InvokesName),
            "type" or "member" => (MentionKind, MentionEdge),
            _ => throw new InvalidOperationException("Unknown Verse source role.")
        };
        // D-04 admits only a stable callable node or the file as an invokes-name
        // anchor. A field, type alias or other non-callable owner cannot anchor it.
        var anchor = use.Role switch
        {
            "import" => FileKey(file),
            "invoke" => use.Owner is { Kind: "callable" } && _stable[use.Owner]
                ? _anchors[use.Owner] : FileKey(file),
            _ => use.Owner is not null && _stable[use.Owner] ? _anchors[use.Owner] : FileKey(file)
        };
        var target = NodeKey(nodeKind.Value, use.Spelling);
        if (!_nodes.ContainsKey(target))
            AddNode(new(target, nodeKind, use.Spelling, properties: Properties()));

        var written = use.Qualifier is null ? use.Spelling : use.Qualifier + "." + use.Spelling;
        var site = VerseIdentity.Site(repository.Value, file.Path, written, use.Role, use.Span);
        var location = file.Location(use.Span);
        var edgeProperties = Properties(("verse.role", new CodeTextProperty(use.Role)),
            ("verse.written-form", new CodeTextProperty(written)),
            ("verse.target-status", new CodeTextProperty("written-only")));
        if (use.Role == "import" && use.Owner is not null)
            edgeProperties.Add("verse.written-scope", new CodeTextProperty(Qualified(file, use.Owner)));
        Edge(edgeKind, anchor, target, site, location, edgeProperties);
    }

    private void ProjectDiagnostic(VerseSource file, VerseDiagnostic diagnostic)
    {
        var site = VerseIdentity.Site(repository.Value, file.Path, diagnostic.Code, "diagnostic", diagnostic.Span);
        var node = NodeKey("diagnostic", site);
        var location = file.Location(diagnostic.Span);
        var properties = Properties(("verse.code", new CodeTextProperty(diagnostic.Code)),
            ("verse.severity", new CodeTextProperty("warning")));
        AddLocation(properties, location);
        AddNode(new(node, DiagnosticKind, diagnostic.Code, properties: properties));
        Edge(CodeEdgeKinds.Contains, FileKey(file), node, site, location);
    }

    private static CodeNodeKind GraphKind(string kind) => kind switch
    {
        "module" => CodeNodeKinds.Namespace,
        "interface" => CodeNodeKinds.Interface,
        "callable" => CodeNodeKinds.Callable,
        "field" => CodeNodeKinds.Field,
        _ => CodeNodeKinds.Type
    };

    private void ValidateEdges()
    {
        foreach (var edge in _edges.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (edge.Evidence.Quality != EvidenceQuality.Structural ||
                !_nodes.TryGetValue(edge.SourceId, out var source) || !_nodes.TryGetValue(edge.TargetId, out var target))
                throw new InvalidOperationException("Verse graph contains an ungrounded structural edge.");
            var valid = edge.Kind.Value switch
            {
                "contains" => source.Kind == CodeNodeKinds.Project || source.Kind == CodeNodeKinds.Namespace ||
                    source.Kind == CodeNodeKinds.Type || source.Kind == CodeNodeKinds.Interface ||
                    source.Kind == CodeNodeKinds.File || source.Kind == SiteKind,
                "declares" => source.Kind == CodeNodeKinds.File && target.SymbolId is not null &&
                    edge.Evidence.Location is not null,
                "imports" => source.Kind == CodeNodeKinds.File && target.Kind == ImportKind &&
                    edge.Evidence.Location is not null,
                "invokes-name" => (source.Kind == CodeNodeKinds.File ||
                    (source.Kind == CodeNodeKinds.Callable && source.SymbolId is not null)) &&
                    target.Kind == InvocationKind && edge.Evidence.Location is not null,
                "verse-mentions-name" => (source.Kind == CodeNodeKinds.File || source.SymbolId is not null) &&
                    target.Kind == MentionKind && edge.Evidence.Location is not null,
                _ => false
            };
            if (!valid)
                throw new InvalidOperationException("Verse graph edge has invalid endpoints or kind.");
        }
    }

    public CodeRelationshipCoverage[] Coverage(IReadOnlyList<VerseSource> files)
    {
        var partial = files.Any(file => file.Partial);
        var unavailable = files.All(file => file.Unavailable);
        var semantic = new[] { CodeEdgeKinds.Calls, CodeEdgeKinds.References, CodeEdgeKinds.ResolvesTo, CodeEdgeKinds.DependsOn };
        var coverage = new List<CodeRelationshipCoverage>();
        foreach (var kind in new[] { CodeEdgeKinds.Contains, CodeEdgeKinds.Declares, CodeEdgeKinds.Imports, CodeEdgeKinds.InvokesName, MentionEdge })
        {
            var emitted = _edges.Values.Count(edge => edge.Kind == kind);
            var state = unavailable && kind != CodeEdgeKinds.Contains ? CodeRelationshipCoverageState.Unavailable :
                partial ? CodeRelationshipCoverageState.Partial : CodeRelationshipCoverageState.Produced;
            // These are same-unit graph endpoints (including spelling nodes),
            // never resolved Verse symbols or imported modules.
            coverage.Add(new(kind.Value, state, emitted, 0, candidates: emitted, internalTargets: emitted));
        }
        coverage.AddRange(semantic.Select(kind => new CodeRelationshipCoverage(kind.Value, CodeRelationshipCoverageState.NotProduced, 0, 0)));
        return coverage.ToArray();
    }

    public async ValueTask WriteAsync(CodeFactOrigin origin, ICodeGraphSink sink, CancellationToken token)
    {
        foreach (var chunk in _nodes.Values.OrderBy(node => node.Id.Value, StringComparer.Ordinal).Chunk(sink.Limits.MaxNodes))
            await sink.WriteBatchAsync(new(origin, nodes: chunk), token).ConfigureAwait(false);
        foreach (var chunk in _declarations.Values.OrderBy(declaration => declaration.Id.Value, StringComparer.Ordinal).Chunk(sink.Limits.MaxDeclarations))
            await sink.WriteBatchAsync(new(origin, declarations: chunk), token).ConfigureAwait(false);
        foreach (var chunk in _edges.Values.OrderBy(edge => edge.Id.Value, StringComparer.Ordinal).Chunk(sink.Limits.MaxEdges))
            await sink.WriteBatchAsync(new(origin, edges: chunk), token).ConfigureAwait(false);
        await sink.WriteBatchAsync(new(origin, completesIndexUnit: true), token).ConfigureAwait(false);
    }

    private void AddNode(CodeGraphNode node)
    {
        Limit();
        _nodes.Add(node.Id, node);
    }

    private void Edge(CodeEdgeKind kind, CodeNodeId from, CodeNodeId to, string site = "", CodeLocation? location = null,
        IReadOnlyDictionary<string, CodePropertyValue>? properties = null)
    {
        Limit();
        var key = new CodeEdgeId(VerseIdentity.Key("verse-edge-v1", repository.Value, kind.Value, from.Value, to.Value, site));
        _edges.Add(key, new(key, from, to, kind,
            new CodeEvidence(EvidenceQuality.Structural, plugin.Id.Value, plugin.Version, location), properties));
    }

    private void Limit()
    {
        if (_nodes.Count + _edges.Count + _declarations.Count >= VerseLimits.Facts)
            throw new InvalidOperationException("Verse graph fact limit exceeded.");
    }

    private CodeNodeId FileKey(VerseSource file) => NodeKey("file", file.Path);
    private CodeNodeId NodeKey(string role, string key) => new(VerseIdentity.Key("verse-node-v1", repository.Value, role, key));
    private string Bucket(VerseSource file, VerseDeclaration declaration) =>
        VerseIdentity.Key("verse-bucket-v1", VerseIdentity.Scope(repository.Value, file.ModulePath, declaration.Owner), declaration.Name);

    private static Dictionary<string, CodePropertyValue> Properties(params (string Key, CodePropertyValue Value)[] properties)
    {
        var result = new Dictionary<string, CodePropertyValue>(StringComparer.Ordinal)
        {
            [CodePropertyKeys.Language] = new CodeTextProperty("verse"),
            ["verse.profile"] = new CodeTextProperty(VerseCodeGraphPlugin.Profile)
        };
        foreach (var (key, value) in properties)
            result.Add(key, value);
        return result;
    }

    private static void AddLocation(IDictionary<string, CodePropertyValue> properties, CodeLocation site)
    {
        properties.Add("verse.path", new CodeTextProperty(site.Path));
        properties.Add("verse.start-line", new CodeIntegerProperty(site.StartLine));
        properties.Add("verse.start-column", new CodeIntegerProperty(site.StartColumn));
        properties.Add("verse.end-line", new CodeIntegerProperty(site.EndLine));
        properties.Add("verse.end-column", new CodeIntegerProperty(site.EndColumn));
    }
}
