# DistriFlow API · project decisions

The API integrates into `develop` and releases to `main`, including when a workspace guide still lists `main` for integration. Use the [shared workflow](workflow.md) for planning, review thresholds and verification evidence. These project decisions take precedence. Keep local rules here so template updates preserve them.

## Delivery

- Track each independently verifiable delivery in [GitHub Issues](../docs/agents/issue-tracker.md). For multiple deliveries, use an epic and native sub-issues. Keep decisions and acceptance examples in the issue. Until publication is authorized, use a local draft.
- Start `feat/<issue>-<topic>` or `fix/<issue>-<topic>` from updated `develop`. Omit the number if unassigned. Keep existing branches when resuming. Use [atomic commits](commits.md).
- Open one PR per delivery into `develop`. Reference the issue with `Refs #N`. Review the combined diff and CI before squash merging. Keep the issue open through release.
- Release through a PR from this repository's `develop` into `main` (default). List included issues, checks and any deployment dependencies. Use a merge commit to preserve shared history. Use `Closes #N` only for issues fully resolved at merge. Close cross-repository work after both PRs and integrated verification. Close the epic when its acceptance criteria are met.
- Require PRs and the `check` job for both long-lived branches. Block force pushes and deletion, and require resolved review threads. Keep `develop` after release. Until protections are enabled, enforce the same rules manually. Publication, merges and changes to remote settings need authorization.

## Agent coordination

- Resolve routine questions locally. Group open product or design choices into a single round when independent. Search narrowly, read a representative implementation and reuse verified context. Use skills only for the relevant step. A skill cannot authorize publication.
- When delegation is requested or required, batch related questions for one explorer with a fresh context. Prefer Sol 6.2 Medium for bounded exploration when available. Reuse that agent for follow-ups. Split implementation only across independent files with agreed contracts.
- Use the [review matrix](workflow.md#clasificación-y-revisión) once per delivery. Send the selected independent reviewer the base, changed files (including new ones), risks and check results. Avoid nested reviews. Reuse the reviewer for corrections.
- Keep the same session for corrections and validation. For a new issue, hand off the branch, decisions, evidence and remaining work through the issue or current plan.

## Scope and contracts

- For business changes, consult the [glossary](../GLOSSARY.md), [MVP](../docs/product/mvp.md) and [open decisions](../docs/product/open-decisions.md). Leave unresolved product decisions to the owner. See [domain guidance](../docs/agents/domain.md) when terminology changes.
- For backend work, follow [technical foundations](../docs/architecture/technical-foundations.md) and [technical decisions](../docs/architecture/technical-decisions.md). Use the closest existing module as the pattern. In worktrees, pass missing local guides from the original checkout. In standalone clones, use these tracked references and flag any gap that affects a decision.
- Domain owns invariants and repository interfaces. Application orchestrates use cases and maps DTOs. Infrastructure implements persistence and depends only on Domain. Controllers delegate to Application. Trust value object validation and normalization.
- Avoid AutoMapper, MediatR, FluentValidation, specifications, generic service abstractions and extra helper layers unless requested. Keep code and architecture documentation in English, product documentation and client-facing messages in Spanish.
- Respect distributor isolation and the permissions of Administrator and SalesRep. Test the authorized action and rejection from another tenant. Treat stock, price snapshots, concurrency and authorization as high risk. Cross-tenant disclosure or irreversible data loss is critical.
- For order changes, follow `src/DistriFlow.Application/Orders/Commands`. Preserve draft editing rules, captured prices, idempotency and stock policy on confirmation or cancellation. Keep the internal movement ledger separate from any stock-history UI outside the MVP.
- For [SignalR](../docs/architecture/realtime.md), check tenant scoping of `/api/hubs/operations` and the HTTP contract consumed by DistriFlow-WEB. Do not modify WEB for an API-only request.

## Verification from the repository root

Follow [CI](../.github/workflows/check.yml) for the current Release commands and [local setup](../docs/validation/local-validation.md) for prerequisites. Use .NET 9, Node 22 and isolated PostgreSQL. Never log credentials or commit development settings.

1. For documentation, check references and run `git diff --check`. For CI changes, lint the workflow and exercise affected conditions. For code, run `dotnet build DistriFlow-API.sln --configuration Release`. Check domain changes with `dotnet run --project verification/DistriFlow.Domain.Checks --configuration Release`.
2. For persistence or integration, point `ConnectionStrings__DistriFlowDb` to a disposable local database. Review migrations and recovery before running `dotnet ef database update --project src/DistriFlow.Infrastructure --startup-project src/DistriFlow.Api`. The application does not migrate on startup.
3. Start the migrated API locally with the CI settings. For HTTP changes, run `node scripts/verify-stage-three.mjs`. For operational workflows, also run `dotnet run --project verification/DistriFlow.Operational.Checks --configuration Release` against the same database. These checks write synthetic data. Match `STAGE3_API_URL` and `OPERATIONAL_API_URL` to the actual API base, normally `http://localhost:5116/api` in CI.
4. Check dependency changes with the NuGet audit flags in CI. Report unavailable audit sources as unverified. For cross-repo changes, verify the corresponding WEB flow before closing the shared issue.
