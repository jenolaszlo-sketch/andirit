# D-LR011 — Identity, migration and compatibility policy

**Status:** accepted, 2026-12-11 · **Commission:** ANDIRIT-LANGUAGE-REGISTRY-01.

## 1. Identifier conventions

| Population | Pattern | Examples |
| --- | --- | --- |
| Languages | lowercase kebab | `csharp`, `typescript`, `javascript`, `elixir`, `verse` (sentinel `all` for cross-language records) |
| Providers | dotted, lowercase | `penghou.hetu.csharp`, `andirit.verse.structural` |
| Common capabilities | kebab words | `source-discovery`, `mcp-query` |
| Catalogue features | dotted, kebab segments (predecessor convention) | `declaration.module`, `typescript.interface-binding` |
| Language-specific capabilities | prefixed, dotted | `csharp.assembly-intelligence`, `elixir.mix-projects` |
| Evidence | dotted | `ev.ec6d-owner-02` |
| Improvements | hyphenated (predecessor convention, lowercase canonical form) | `li-elx-01`, `li-ecm-07`, `li-cs-01` |
| Competitive assessments | hyphenated | `comp-01` |

Registry identifiers are the canonical form. Display forms may differ: the
improvement backlog displays `LI-ELX-01` (uppercase) and the competitive
inventory displays `COMP-01`; the validator binds the lowercase registry
identifier to the uppercase display occurrence in those documents, which is the
migration binding between representations.

## 2. Preservation rules

1. **Stable identity is semantic.** An identifier must never be reassigned to a
   materially different capability. Renaming requires a recorded migration.
2. **Predecessor identifiers are preserved:** all 46 catalogue feature IDs, the
   predecessor-added `typescript.interface-binding`, all 29 `LI-*` backlog
   identifiers and all 6 `COMP-*` assessment identifiers. No predecessor
   identifier was renamed, merged, split or dropped in this commission.
3. **Origin is recorded.** Every feature carries `origin`:
   `language-feature-matrix` (identity established in the permanent catalogue)
   or `registry-extension` (new identifier introduced here). New identifiers
   introduced by this commission are the language-specific capabilities
   (`csharp.assembly-intelligence`, `csharp.external-dependency-intelligence`,
   `csharp.semantic-find-usages`, `csharp.call-hierarchy`,
   `csharp.test-identification`, `csharp.roslyn-semantic-binding`,
   `elixir.typespecs`, `elixir.behaviours`, `elixir.protocol-implementation`,
   `elixir.pipeline-invocations`, `elixir.mix-projects`,
   `elixir.otp-intelligence`, `elixir.phoenix-ecto`, `verse.attributes`,
   `verse.complex-annotations`, `verse.interpolation`,
   `verse.bracket-and-failure`, `verse.concurrency`, `verse.subscription`,
   `verse.external-declarations`, `verse.tabs-mixed-indentation`,
   `verse.anonymous-and-local-scopes`). Each follows the catalogue's
   language-prefix convention and carries its catalogue relationship where one
   exists.
4. **Catalogue binding is validated.** A feature with origin
   `language-feature-matrix` whose identifier does not appear in
   `docs/language-feature-matrix.md` fails validation (`REL-BINDING-CATALOGUE`)
   — this is the mechanical migration gate: an obsolete or silently reassigned
   identifier cannot pass.
5. **Schema compatibility.** `schemaVersion` is `const "1.0.0"`; any future
   breaking change requires a new schema version, a migration section here, and
   dual acceptance of the old and new registry versions during transition.
   `registryVersion` follows semver and is bumped whenever the meaning of any
   record changes.

## 3. Migration procedure (future)

To retire or replace an identifier:

1. Add the replacement record with its own identifier.
2. Keep the old record with `support = N`, a note naming the replacement, and
   this migration section updated.
3. Keep all references (cells, evidence, improvements) intact; the validator's
   reference checks then pass for both.
4. Record the retirement in the catalogue amendment log and the changelog of
   the commission that performed it.

## 4. Non-identity attributes

Display names, definitions, extents and limitation text may change freely; they
are not part of identity. Changing a *support class*, *evidence class* or
*release claim* is a claim change and follows the lifecycle standard
([lifecycle-standard.md](lifecycle-standard.md)).