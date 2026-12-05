# Local Git hooks

`pre-push` is a local guardrail for the PR-only `main` workflow. It is **not**
tracked in `.git/hooks/`; only this template is tracked.

## Install

```bash
install -m 755 scripts/hooks/pre-push .git/hooks/pre-push
```

## Behavior

- Direct pushes to `main` are blocked with an explanatory message.
- Feature-branch pushes are allowed.
- For a deliberate one-off, override with:

```bash
BP_ALLOW_MAIN_PUSH=1 git push origin main
```

`git push --no-verify` bypasses the hook entirely. This is a local guardrail
because GitHub Free does not offer branch protection or rulesets for private
repositories; it is not a substitute for server-side protection.
