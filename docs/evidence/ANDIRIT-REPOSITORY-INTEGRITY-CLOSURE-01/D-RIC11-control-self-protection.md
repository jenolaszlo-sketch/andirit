# D-RIC11: CONTROL SELF-PROTECTION ARCHITECTURE

**Commission:** ANDIRIT-REPOSITORY-INTEGRITY-CLOSURE-01 (Phase C)

## 1. Design principle

The controls cannot protect themselves technically — a mechanism that evaluates a
change can be changed by that change. What they can do is make an unauthorised
change **visible, scoped and auditable**:

1. **Scope containment** — the control paths are ordinary paths under the
   admission policy. Modifying them requires an explicit `authorized-modify`
   declaration. An undeclared modification is refused.
2. **Fail-closed dependencies** — if the control's own dependencies are missing
   or malformed, the hook refuses rather than skipping.
3. **Publish-and-cannot-erase** — any weakening that does land is published
   history, which force-push protection keeps visible.
4. **Separation of policy from evaluation** — the policy (manifest) is data, and
   the evaluator is code. Changing the evaluator requires a scope declaration;
   changing the policy requires the local manifest, which is not published.

## 2. Implemented behaviour

| Property | Implementation | Witness |
|---|---|---|
| Unauthorised control modification refused | control paths require `authorized-modify` | CI-10 |
| Legitimate control evolution accepted | same modification with a declared scope | CI-11 |
| Missing control dependency fails closed | pre-commit exits 1 when `tools/repo-integrity` is absent | CI-28 |
| Malformed/forged ownership state never confers ownership | well-formedness gate | CI-16 |
| Malformed admission manifest is a control error | strict manifest parsing | RI-12, RI-13 |
| Line-ending damage to a control file detected | whitespace classification | RI-17 |

## 3. Governance mechanism for legitimate evolution

A commission that needs to change a control declares it:

```
commission <id>
baseline <full sha>
authorized-add tools/repo-integrity/*
authorized-modify tools/repo-integrity/*
```

The declaration is visible in the commission's own manifest, and the resulting
commit is reconciled against it. Evolution is therefore **recorded by
construction** rather than by convention.

## 4. What this architecture does not provide

- It does not stop an administrator.
- It does not stop a weakening commit when the pusher also weakens the workflow.
- It does not detect a change to `core.hooksPath` or the local manifest.
- **It is not a security boundary, and none of the documents in this commission
  describe it as one.**