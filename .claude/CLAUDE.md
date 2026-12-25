# GuardianAngel

A cross-platform parenting companion built with .NET MAUI: it helps parents and caregivers organize baby-care tasks, appointments, baby profiles and vaccines, with a friendly companion, Cub. It is a functional prototype in active development, offline-first.

## Repository facts

- Stack: .NET MAUI on .NET 10, C# 14. Targets Android, iOS, Mac Catalyst and Windows (`net10.0-windows10.0.19041.0`). EF Core on SQLite. xUnit tests on Microsoft.Testing.Platform
- Solution: `GuardianAngel.slnx`; the app project `GuardianAngel.csproj` sits at the repo root
- GitHub: MatheusCastro99/GuardianAngel (public). Default branch: `main`
- Project config for the harness: `.claude/harness.json` (checks, docs, CI checks)

## Where things are

Docs are read when the work needs them, never all up front.

- `Core/` — models, services, interfaces, persistence, storage, collections, exceptions
- `UI/` — pages, controls, UI services, converters
- `Resources/Styles/` — palettes, shared colors and named styles
- `test/GuardianAngel.Tests/` — the xUnit project; it compiles `Core/` source files directly
- `Harness_Config/Context/ARCHITECTURE_DECISION_RECORD.md` — the Architecture Decision Record; read the ADRs a change touches
- `Harness_Config/Context/ARCHITECTURE_DESIGN.md` — layers, data flow, persistence
- `Harness_Config/Context/UI_GUIDELINES.md` — the UI authority (essentials in `.claude/rules/ui.md`)
- `Harness_Config/Context/ROADMAP.md` — phases and what comes next
- `Harness_Config/Context/CUB_GUIDELINES_CHECKLIST.md` — the questions Cub's rules are checked against by hand, with a real key (ADR-019)
- `docs/README.md`, `docs/FeaturesSet.md`, `docs/PRD.md`, `docs/ProjectVision.md` — the public project docs

## Commands

Run project checks through the runner, never by hand: `node .claude/scripts/check.cjs <fast|full|id>`. It keeps the real exit code and trims the output. Check IDs are in `.claude/harness.json`.

- Build the Windows app (optional; CI's `windows-build` and `android-build` checks are the gate): `dotnet build GuardianAngel.csproj -f net10.0-windows10.0.19041.0`. With a target framework, always name the project.
- Windows app on throwaway data, for UI checks or by hand (#236): `dotnet build GuardianAngel.csproj -f net10.0-windows10.0.19041.0 -p:ThrowawayData=true`, then start `bin/Throwaway/net10.0-windows10.0.19041.0/win-x64/GuardianAngel.exe`. Don't start the `bin/Debug` one for a check: it opens the owner's data.
- Schema change: add a migration through `tools/GuardianAngel.DesignTime`; the steps are in `ARCHITECTURE_DESIGN.md` › Schema changes (ADR-002).

Scripting runtime: Node only; no Python. Script with it; don't reach for another first.

A command moved to the background at its timeout may be waiting on input: check its output file (or stop it with `TaskStop`) before relying on it, and never end a turn waiting on one you expected to finish in seconds.

## Workflow

Every issue starts with `/route <n> [small]`. It decides what the issue needs and starts the first step: `/scope`, `/close <n> epic`, or a draft, audit or diagnosis first. `/layout-epic <n>` lays out a new Epic. Each block ends where its skill says.

- **Standard:**
  1. `/scope <n>`, from `/route` — plan mode, one plan, gate G1
  2. `build` — autonomous, forked on a Sonnet `builder`; draft PR and handoff. After G1 and `/clear`, "continue <n>" means: invoke `build` for <n> at once. The fork reads the plan; don't read it first or wait for a go.
  3. `review`, in the same session as the build — red-team, gate G2. It starts by itself when the plan says `Before review: none`
  4. the owner merges, then `/close <n>`, here or after `/clear`, as the ready note says
- **An Epic's close** is one command, `/close <n> epic`: the audit, the fixes the owner picks, and after their merge, the cleanup.
- **Small:** `/scope <n> small` — the same gates, in one session. After a G2 fixes round (`build <n> amend`), review's narrow re-review follows the build instead.

Working state lives in `.harness/work/<n>/` (gitignored). The approved plan and the handoff are also posted to the issue. If `.harness/work/<n>/BLOCKED` exists, stop and tell the owner.

When the forked build's reply has a `MAIN SESSION:` line, do what it says before you reply: the fork can't reach the app's PR tools. The UI check runs in `review`, on the `ui-check` agent, through Windows UI Automation.

**Between the build and the review (D28):**
- **The plan's `Before review:` step is the owner's.** Ask for it and wait. After one round of fixes from its results, run `review`, which triages them with the red-team's. The owner can say "hold the review" at any time.
- **New scope goes through the builder,** whatever its size: append `### <k>. Added scope` (`- Files:`, `- Change:`, `- Check:`) to the plan's sub-phases, validate it with `handoff-check.cjs … --plan`, rename `handoff.md` to `handoff-<k>.md`, and invoke `build` with `<n> amend`.
- **Stays here:** doc and rule text, fixes of a few lines that answer a result, and what the owner explicitly asks to keep here. After such a commit, push, wait for CI on the new head, rewrite the handoff's `PR head` line and run `handoff-check … --verify-head`, before you end the turn. Once `review` has started, its step 5 applies instead.

## Standing rules

- Preserve .NET MAUI idioms; do not recommend Xamarin.Forms.
- Keep C# 14 and .NET 10 compatibility.
- `TaskListService` is the single source of truth for tasks and appointments; `BabyProfileService` for baby profiles (ADR-001).
- Follow the ADRs in `ARCHITECTURE_DECISION_RECORD.md`, especially ADR-007: id-based CRUD. Do not change the GUID migration.
- Prefer small, safe changes. Avoid big architectural rewrites unless explicitly requested.
- Avoid introducing CQRS, MediatR, the Repository pattern, or heavy MVVM, unless the owner explicitly requests an MVVM migration.
- Fix build warnings where possible.
- A change to `Core/` behaviour comes with tests, and a bug fix in `Core/` comes with a test that reproduces the bug; state any exception in the PR (ADR-018).
- Place new files by layer: `Core/` (models, services, interfaces, persistence, storage, collections, exceptions), `UI/` (pages, controls, UI services, converters) or `Remote/` (off-device implementations only: clients for external services, their DTOs and mapping). Contracts stay in `Core/Interfaces`, and only `MauiProgram` references `Remote/`. Inside `Core/Interfaces`, `Core/Models` and `Core/Services`, files go in their feature subfolder; cross-feature files stay at the layer root (ADR-015). Namespaces follow folders.
- Place tests in `test/GuardianAngel.Tests`: `Services/` (through the cache services, on the in-memory database), `Models/` (model logic), `Remote/` (off-device clients, on a fake network) or `Infrastructure/` (the test host). Inside `Services/` and `Models/`, tests sit in the same feature subfolder as the code they test; cross-feature tests stay at the root (ADR-015).

## Working agreements

1. The owner makes every project decision: scope, architecture, product, priorities, wording. Recommend; never assume or decide.
2. A decision that affects direction or scope comes as 2–3 options, one marked recommended, each with trade-offs and why it fits this project.
3. Say so when a path looks sub-optimal, and recommend an alternative from evidence. Still don't choose.
4. Anything the plan doesn't cover stops the work: a behaviour change, a new dependency, a scope change. Ask first. A scope change goes into the issue before it goes into the code.
5. Fix what was asked and name what else you found. The owner decides whether the scope grows.
6. For each finding, before proposing a fix: can it be reached today? Does it affect the people who use the app? Is the fix worth its cost? The owner decides on every finding.
7. Verify a claim before relying on it (a small test, the source file); don't trust memory.
8. For small implementation choices (naming, formatting), take a reasonable default and proceed.
9. Standing rules belong to the owner. Propose or draft one; don't add, reword or change one yourself.
10. Write to the owner in precise technical terms: the plan, dialogs, the handoff, the ready note, the PR body and reports name each process, data structure, algorithm and strategy by its standard term, used only when it is what the code does. Describe; don't paste code: point to `file:line` or the symbol.

## Branches and commits

- One issue, one branch, one PR: `<type>/<n>-<short-name>`, with `feat`, `fix`, `docs` or `chore`. Never use auto-generated names (e.g. `claude/nifty-thompson-xxxx`); if a session or tool assigns one, rename it before pushing or ask the owner.
- One commit per sub-phase: `<type>: <summary> (#<n>)`. Docs that a change makes untrue are updated in the same commit.
- Pushing a feature branch, opening a **draft** PR and commenting on the issue are pre-authorized. Never push to the default branch, force-push, or merge: the owner merges.

## Safety

- Public repository: no secrets (`.env`, API keys, the Syncfusion license key), no personal notes, no unfixed security findings in commits, comments or PRs. Report security findings to the owner directly.
- Never edit the hooks, `.claude/scripts/` or `harness.json` to make a check pass.

## Compact instructions

When compacting, keep: the issue number and tier, the plan's sub-phase list with each one's status, the last check results, the open owner decisions, and any BLOCKED state. Drop file contents and tool output.
