# GitHub Issues · DistriFlow

Use `matiasmartinn/DistriFlow-API` for backend and shared API/WEB issues. Check the [delivery rules](../../.agent-workflow/project.md#delivery) for branches, PRs and release closure.

## Identity and authorization

Use GitHub CLI. When the local Git alias `df-gh` is configured for this checkout, run `git df-gh` in place of `gh` for all project requests, including the examples below. It selects the personal credential for that process. Never switch the machine's active account or store tokens in Git configuration.

Before writing, verify `git df-gh api user --jq .login` and `git df-gh repo view --json nameWithOwner,viewerPermission`. On clones without the alias, verify the equivalent commands under the intended account. Stop on an unexpected account, target or missing permission. Keep drafts local until authorized to publish.

## Local drafts

Keep unpublished plans, next steps and session notes in `docs/local/` (ignored by Git). Once published, update the issue directly. Keep lasting product and architecture rules in their respective guides.

## Planning and triage

- Search existing issues with `gh issue list --state all --search "<topic>"`. Read relevant issues with `gh issue view <number> --comments`.
- Use the [epic](../../.github/ISSUE_TEMPLATE/epica.md), [enhancement](../../.github/ISSUE_TEMPLATE/mejora.md) or [bug](../../.github/ISSUE_TEMPLATE/bug.md) template. GitHub CLI can publish the prepared body with `gh issue create --title "<title>" --body-file <file>`.
- Use the [five triage labels](triage-labels.md). Mark work ready for an agent only when acceptance criteria are testable and blocking decisions are resolved. Track progress in the issue and linked PRs.
- For shared work, link both PRs and describe integration order. Summarize evidence and remaining deployment steps before manual closure.

## Sub-issues and dependencies

Use GitHub sub-issues and native dependencies. If `gh issue edit --help` lists both flags, use `gh issue edit <parent> --add-sub-issue <child>` and `gh issue edit <child> --add-blocked-by <blocker>`.

Otherwise, get the numeric database ID with `gh api repos/{owner}/{repo}/issues/<number> --jq .id`. Use it in the relevant request.

- `gh api --method POST repos/{owner}/{repo}/issues/<parent>/sub_issues -F sub_issue_id=<child-id>`
- `gh api --method POST repos/{owner}/{repo}/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-id>`

Use native blockers only when the prerequisite must be released first. For work in the same release, record merge order in the epic and verify the prerequisite in `develop` before starting the dependent change. Count open blockers with `gh api repos/{owner}/{repo}/issues/<number> --jq .issue_dependencies_summary.blocked_by`. If native links are unavailable, use `Part of #<parent>` and `Blocked by: #<n>` in the child body.
