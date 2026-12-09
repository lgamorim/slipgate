# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Slipgate is a Quake-format level toolchain for Unity 6: parse TrenchBroom `.map` files, turn brushes into game-ready meshes/colliders/entities, and validate level flow (reachability, softlocks, lock chains) with a graph-based analysis layer. **Design doc 0001 ([docs/design/0001-architecture-and-roadmap.md](docs/design/0001-architecture-and-roadmap.md)) is the plan of record** — read it before making architectural decisions. It contains the domain primer (.map format, brush→mesh pipeline, FGD), the mini-ADRs (D1–D6), the phase roadmap (Phases 0–6, plus post-v1.0 dogfooding), and the non-goals (no BSP import, no Q2/Q3 curved patches, no id Software assets — treat these as a contract).

**Current status: pre-alpha, design phase.** No solution or source code exists yet; work proceeds phase by phase per the roadmap, each phase broken into M-number milestones (one PR each) during phase planning.

## Architecture (dependency direction is downward only)

```
Slipgate.Unity (UPM: unity/com.lgamorim.slipgate) — ScriptedImporter, Burst kernel, entity binder, editor UX
Slipgate.Analysis — flow-graph builder + validators (graph library to be decided), powers `slipgate lint`
Slipgate.Geometry — brush→MeshData kernel; managed reference impl is the correctness oracle for the Burst backend
Slipgate.Core — .map/FGD/WAD parsers, immutable AST (stays in map units), writer; zero Unity deps
```

Cross-cutting invariants that span layers:

- The AST stays in **map units**; scale conversion (default 32 units = 1 m) happens exactly once, at mesh emit in the Unity layer.
- The **managed geometry backend is the oracle** for the Burst backend — they must always agree; parity tests run on every corpus map.
- FGD is **generated output** from C# attributes (`[PointEntity]`, `[BrushEntity]`, `[EntityProperty]`) via a Roslyn source generator (`src/Slipgate.Generators/`) with a reflection fallback — both paths pass the same tests. C# components are the single source of truth for entities.
- Differential testing against func_godot output is the geometry acceptance bar.

Path-scoped rules live in `.claude/rules/project/` — `parsers.md`, `geometry.md`, `unity.md`, `generators.md`, `cli.md`, `frameworks.md`, and `testing.md` apply when touching those areas and carry the binding invariants (epsilons, winding order, special texture routing, etc.).

## Commands

Standard .NET workflow once code exists (all must be clean before declaring work finished — `TreatWarningsAsErrors` is on):

```powershell
dotnet build                                          # zero warnings required
dotnet test                                           # run after every change
dotnet test --filter "FullyQualifiedName~<TestName>"  # single test
dotnet format                                         # required to pass
dotnet pack                                           # runs in CI from day one
```

Layout: source in `src/<ProjectName>/`, unit tests in `test/<ProjectName>.UnitTests/` and corpus-reading tests in `test/<ProjectName>.IntegrationTests/` (singular `test`), one `.slnx` at repo root, shared MSBuild props in `Directory.Build.props`. Unity package tests run headless via GameCI in CI.

## Provenance rules (licensing)

Slipgate is Apache-2.0. [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) depends on these rules:

- **Never port code from GPL projects** — TrenchBroom (GPL-3.0) and ericw-tools (GPL-2.0) are reference-only, for file-format and concept understanding.
- Ports from MIT-licensed projects (func_godot, Scopa) are allowed but **must be recorded in THIRD_PARTY_NOTICES.md in the same commit**, with upstream link and original copyright notice.
- Never include id Software assets; sample content uses license-checked free texture sets with notices in `samples/`.

## Conventions

@.claude/rules/core/coding-standards.md
@.claude/rules/core/design-principles.md
@.claude/rules/core/architecture.md
@.claude/rules/core/testing-philosophy.md
@.claude/rules/core/workflow-core.md
@.claude/rules/overlays/workflow-team.md
@.claude/rules/archetype/library.md
@.claude/rules/archetype/unity-package.md
@.claude/rules/overlays/unity-engine.md
@.claude/rules/overlays/benchmarks.md
@.claude/rules/overlays/workflow-agent-review-team.md

These modules are copied from the shared [claude-rules](https://github.com/lgamorim/claude-rules) repository by its `tools/sync.ps1`, composed as `-Profile unity-package -Add workflow-agent-review-team`. The added overlay makes the set a composition that matches no profile, so the modules are imported directly. Never edit them here: a change is made in claude-rules and arrives with the next sync. The sync stamps its source commit and the composition into `.claude/rules/.sync-source`, so audit for drift from a claude-rules checkout with `-Target` and `-Check` alone:

```powershell
./tools/sync.ps1 -Target <path-to>\slipgate -Check
```

Slipgate has a single maintainer but follows the team workflow: the pull request is where CI gates a merge and where each milestone is recorded.

Slipgate's own rules live in `.claude/rules/project/`, which Claude Code loads without an import: `workflow.md` (phases and M-number milestones, branch naming, branch protection, versioning and tagging, GitHub milestones) and the path-scoped files named under Architecture above. A new convention or correction for this repo is recorded there.

## Process notes

- The shared and project rules above load automatically — follow them (plan approval before phase execution, one `feature/M<number>-<desc>` branch and squash-merged PR per milestone, never commit to `master`).
- Update [CHANGELOG.md](CHANGELOG.md) (Keep a Changelog format, `[Unreleased]` section) as part of user-facing changes.
- Phase exit criteria are copied from design doc §6 into the phase's GitHub milestone, whose description lists the composing M-numbers — a phase is done when its exit criterion demonstrably holds, not before.
