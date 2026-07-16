# Slipgate — A Modern Quake-Format Level Toolchain for Unity

**Status:** Accepted · **Author:** Luís Amorim (with Claude) · **Date:** 2026-07-16
**Name:** *Slipgate* — after the Quake 1 teleporter.

---

## 1. Vision

Make TrenchBroom a first-class level editor for Unity. A designer blocks out a level in TrenchBroom, saves the `.map` file into `Assets/`, and Unity imports it like any other asset: game-ready meshes, materials, colliders, trigger volumes, entities bound to C# components, lightmap UVs, and NavMesh markup — with full reimport-on-save iteration. On top of that, a **graph-based level-analysis layer** validates connectivity, reachability, and progression logic at import time and in CI.

The workflow target is the func_godot experience, ported to Unity idioms, plus analysis capabilities that no existing tool in any engine offers.

## 2. Landscape and positioning

This is not a greenfield space, and the design doc should be honest about that:

| Project | Engine | Status | Coverage |
|---|---|---|---|
| **func_godot** (ex-Qodot) | Godot | Active, the gold standard | Full Q1 pipeline, FGD, smoothing, metadata |
| **Scopa** | Unity 2022.3+ | Closest competitor; core Q1 MAP only | MAP/RMF/VMF/JMF import, WAD, FGD export, Burst-based |
| **Qunity** | Unity | Early stage, preview | Q1 MAP + WAD, port of Qodot concepts |
| **QMap2Unity / BSP loaders** | Unity | Stale / niche | Partial, often BSP-based (requires compile step) |

**Positioning decision:** differentiate, don't clone. Scopa already does credible Q1 import. Slipgate wins on four axes:

1. **Entity binding as a framework, not a callback.** Attribute-driven, source-generator-backed mapping from FGD classnames to `MonoBehaviour`s, with typed `targetname`/`target` wiring compiled into UnityEvents. Scopa leaves this largely to the user.
2. **Graph-based level analysis.** Import-time construction of the level's flow graph (rooms/portals/entities), with validators: player-start reachability, key/door lock-chain solvability, softlock detection, trigger-cycle detection, dead-end reports. Runs headless in CI (`slipgate lint level.map`). Nothing in the Unity or Godot ecosystem does this.
3. **Unity 6 native.** URP-first materials, `ScriptedImporter` with proper dependency tracking, Burst/Jobs geometry kernel, Entities-compatible mesh output, ProBuilder round-trip conversion for touch-up edits.
4. **Engine-agnostic core.** The parser + geometry kernel ship as a plain .NET library on NuGet (`Slipgate.Core`), usable from CLI tools, tests, and CI without Unity. Unity integration is a thin UPM package on top. This mirrors the SqlBound layering and makes the hard parts differentially testable against func_godot's output.

Secondary decision: evaluate contributing parser fixes upstream to Scopa where trivially portable — good citizenship, and it de-risks accusations of fragmenting a tiny niche.

## 3. Constraints and non-goals

- **Unity 6.3 LTS+ only.** No 2022.3 back-compat; it halves the API constraint surface.
- **Valve 220 map format is the primary target** (TrenchBroom's default for modern configs); standard Quake 1 format supported read-only. Quake 2/3 brush primitives (`brushDef`/`patchDef`) are out of scope for v1 — curved patches are a different geometry problem.
- **No BSP compilation.** Slipgate consumes `.map` source directly; vis/lighting are Unity's job (lightmapper, occlusion culling). BSP import is a non-goal.
- **No shipping id Software assets.** WAD2/WAD3 *parsing* is in scope; sample content uses free texture sets (e.g., Prototype/Makkon-style, license-checked).
- **License:** Apache-2.0.

## 4. Domain primer (what the code must implement)

### 4.1 The .map format
A `.map` file is a list of **entities** (key/value dictionaries), each optionally owning **brushes**. A brush is a convex solid defined as an intersection of half-spaces; each face line gives three points defining a plane, a texture name, and UV data. Valve 220 adds explicit U/V axis vectors per face (needed for correct texture lock under rotation). TrenchBroom stores its layer and group metadata as `_tb_*` entity properties (a group entity carries `_tb_type`, `_tb_name`, and `_tb_id`; each member names its group's id in `_tb_group`); the parser must preserve them for hierarchy reconstruction in Unity.

### 4.2 Brush → mesh
The classic pipeline, per brush:
1. **Vertex generation:** intersect every plane triple; keep points that lie inside all half-spaces (epsilon ≈ 1e-4 in map units); deduplicate within epsilon.
2. **Winding:** for each face, collect its vertices and sort them counter-clockwise around the face normal.
3. **Interior-face culling (CSG-lite):** within a merge group (worldspawn, or a single brush entity), drop faces fully occluded by an adjacent brush's volume. Special texture names (`clip`, `skip`, `trigger`, `origin`) route to collider-only / discard / volume paths instead of render mesh.
4. **UV projection:** standard format = axis-aligned projection from the dominant normal axis; Valve 220 = project onto the stored U/V axes with offset/rotation/scale. Texel scale ties to the unit scale decision (§5.3).
5. **Merge & emit:** group triangles by material, weld within smoothing groups (`_phong` / angle threshold), compute normals/tangents, generate lightmap UV2.
6. **Colliders:** one convex `MeshCollider` per brush by default (brushes are convex by construction — free convex decomposition); merged concave collider as an opt-in for static worldspawn.

### 4.3 FGD (Forge Game Data)
The entity-definition format TrenchBroom consumes: classnames, properties with types/defaults, editor hints (size, color, model). Slipgate treats FGD as *generated output* from C# attributes — the C# components are the source of truth, exported to `.fgd` plus a TrenchBroom `GameConfig.cfg`, so the editor and the game can never drift apart.

## 5. Architecture

```
┌────────────────────────────────────────────────────────┐
│ Slipgate.Unity (UPM package)                           │
│  ScriptedImporter · Material resolver · Entity binder  │
│  ProBuilder bridge · NavMesh markup · Editor UX        │
├────────────────────────────────────────────────────────┤
│ Slipgate.Analysis (NuGet + UPM)                        │
│  Flow-graph builder · Validators · CLI linter          │
├────────────────────────────────────────────────────────┤
│ Slipgate.Geometry (NuGet, Unity-math-compatible)       │
│  Winding · CSG-lite culling · UV projection · Welding  │
├────────────────────────────────────────────────────────┤
│ Slipgate.Core (NuGet, zero Unity deps)                 │
│  .map / FGD / WAD2/WAD3 parsers · AST · Writer         │
└────────────────────────────────────────────────────────┘
```

### 5.1 Slipgate.Core (netstandard2.1 + net10.0)
Hand-rolled recursive-descent parser over `ReadOnlySpan<char>` (no regex — .map files reach tens of MB and import latency is the UX). Produces an immutable AST: `MapDocument → Entity[] → Brush[] → Face[]`. Includes a **writer** for round-tripping (needed for ProBuilder-edit-then-export and for the FGD/gameconfig generators). Ships a `slipgate` CLI (`parse`, `stats`, `lint`, `export-fgd`).

### 5.2 Slipgate.Geometry
Pure functions over the AST producing engine-neutral `MeshData` (positions/normals/UVs/indices per material group). Two backends behind one interface: a managed reference implementation (used for tests and the CLI) and a **Burst/Jobs implementation** inside the Unity package that parallelizes per-brush vertex generation and per-group welding. The reference implementation is the correctness oracle for the Burst one.

### 5.3 Key decisions (mini-ADRs)

**D1 — Scale: 32 map units = 1 meter, configurable.** Quake's 32u ≈ player width maps cleanly; func_godot defaults are similar. Stored on the importer asset, applied at mesh emit so the AST stays in map units.

**D2 — ScriptedImporter over menu-command import.** Native `ScriptedImporter` for `.map` gives dependency tracking, reimport-on-save, and prefab-variant workflows for free. A manual "import into scene" command exists only as a debugging path.

**D3 — CSG-lite, not full CSG.** Full boolean CSG (BSP merging à la ericw-tools) is epsilon hell and unnecessary: TrenchBroom designers work in sealed convex brushes. Occluded-face culling recovers ~90% of the overdraw win at ~10% of the robustness risk. Revisit post-v1 if profiling demands it.

**D4 — Entity binding via source generator with reflection fallback.** `[PointEntity("info_player_start")]` / `[BrushEntity("trigger_hurt")]` / `[EntityProperty("wait", Default = 0.5f)]` attributes on MonoBehaviours. A Roslyn source generator emits the classname→component registry and typed property setters (no per-import reflection cost, IL2CPP-safe); reflection fallback keeps the package usable without the generator. This is home turf given SqlBound.

**D5 — Materials: name-based resolver chain.** Texture name → search configured folders for a matching Material → fall back to auto-created URP Lit from WAD/loose texture → fall back to a loud checkerboard. Resolvers are pluggable (interface + default implementations) so HDRP/BiRP users aren't blocked.

**D6 — Graph model.** Rooms are derived via brush adjacency clustering of worldspawn + door/portal entities as cut points; entities become nodes; `target`/`targetname`/`killtarget` become directed edges; keys/locks annotate edges with guard conditions. A graph library's directed-graph, reachability, and cycle algorithms drive the validators. Which library is not settled: it is decided at Phase 5 planning, and it needs a `netstandard2.1` build so the Unity package can load it. This doubles as a public API: `level.FlowGraph` at runtime for AI/director systems (a Doom Eternal-style pacing director is a natural consumer).

## 6. Phases and milestones

Delivery has two tiers. A **phase** is a versioned slice of this roadmap: each phase below maps to its own minor version (Phase 0 → `0.0.x`, Phase 1 → `0.1.x`, …) and one GitHub milestone, and closes only when its exit criterion demonstrably holds. Phase 6 is the versioning exception: it closes at `v1.0.0` rather than `0.6.0`. A **milestone (M-number)** is a PR-sized unit of work inside a phase — one `feature/M<number>-<desc>` branch, one squash-merged PR, one prerelease bump. M-numbers are globally sequential across the project and are enumerated during phase planning (in the phase's GitHub milestone description), not here: carving a phase into milestones is part of the plan presented for approval before execution starts.

Effort assumes an agentic workflow (Claude Code + subagents) with the maintainer as architect/reviewer; solo-manual estimates in parentheses for calibration.

**Phase 0 — Spike (`0.0.x`; 2–4 days agentic; 1–2 wk manual).**
Parse one TrenchBroom Valve 220 map, brute-force vertex generation + winding, dump an OBJ. No Unity. Kills the biggest unknown (geometry math correctness) immediately. No package is published from this phase. *Exit: a TrenchBroom room opens correctly in Blender.*

**Phase 1 — Slipgate.Core (`0.1.x`; 1–1.5 wk agentic; 4–6 wk manual).**
Full .map parser (standard + Valve 220, TB layers/groups), FGD parser, WAD2/WAD3 reader, writer/round-trip, CLI skeleton. Golden-file test corpus: 20+ real maps (Quake SDA-adjacent free maps, func_godot's test maps). Property tests: parse→write→parse is identity modulo formatting. *Exit: NuGet-publishable core, >95% corpus parse rate.*

**Phase 2 — Geometry kernel (`0.2.x`; 1.5–2 wk agentic; 6–8 wk manual).**
Winding, dedup, interior-face culling, both UV projections, smoothing groups, tangents, `MeshData` emit. Differential testing against func_godot: import the same map in Godot, export both to glTF, compare vertex sets within epsilon. The epsilon-robustness work lives here — budget for it. *Exit: pixel-comparable geometry parity with func_godot on the corpus.*

**Phase 3 — Unity importer (`0.3.x`; 1–1.5 wk agentic; 4–6 wk manual).**
`ScriptedImporter`, prefab generation with TB group hierarchy, material resolver chain, per-brush convex colliders, trigger volumes, Burst backend with managed-oracle tests, reimport-on-save. *Exit: TrenchBroom→save→alt-tab→playable in Unity, sub-second for a mid-size map.*

**Phase 4 — Entity framework + editor round-trip (`0.4.x`; 1–1.5 wk agentic; 4–6 wk manual).**
Attribute system + source generator, target/targetname → UnityEvent wiring, FGD + TrenchBroom gameconfig export (`slipgate export-fgd` and a Unity menu item). *Exit: define a `trigger_door` MonoBehaviour in C#, see it in TrenchBroom's entity browser, place it, and have it work in play mode with zero manual wiring.*

**Phase 5 — Analysis suite (`0.5.x`; 1–2 wk agentic; 4–8 wk manual).**
Flow-graph builder on the chosen graph library, validators (reachability, lock-chain solvability, softlock, orphan triggers), import-time warnings in the Unity console, `slipgate lint` in CI via GitHub Action. *Exit: a deliberately broken map (key behind its own door) fails CI with an explanation.*

**Phase 6 — Polish for v1.0 (closes at `1.0.0`; 1.5–2 wk agentic; 6–8 wk manual).**
Lightmap UV2 generation, NavMesh area markup from face flags, ProBuilder conversion (one-way `.map`→ProBuilder mesh for touch-ups), URP sample project, docs site, OpenUPM + NuGet release. *Exit: v1.0.0 tagged; the sample is a small playable Quake-style arena.*

**Post-v1.0 — Dogfood (ongoing).**
Build the maintainer's FPS level project on Slipgate; the flow graph models the encounter/flow pacing. Every friction point becomes an issue. This is where the tool earns its README claims — and the level project supplies the launch blog post. Not a phase: it has no exit criterion or version boundary.

**Roll-up: ~7–10 weeks agentic part-time to v1.0** (vs. roughly 6–9 months solo-manual). Phases 1 and 2 are the risk-bearing 40%; if Phase 2's differential testing goes well, everything downstream is conventional Unity tooling work.

## 7. Testing strategy

- **Golden corpus:** real maps, snapshot-tested at AST, MeshData, and prefab-hierarchy levels.
- **Differential:** func_godot geometry parity (Phase 2), TrenchBroom's own parser as an FGD oracle.
- **Property-based:** round-trip identity; every generated brush mesh is closed/manifold; every winding is planar and convex; culled faces are provably occluded.
- **Oracle pattern:** managed geometry backend validates the Burst backend on every corpus map in CI.
- **Analysis validators** get adversarial fixture maps (softlocks, cycles, unreachable keys) as regression tests.

## 8. Risks

| Risk | Likelihood | Mitigation |
|---|---|---|
| Epsilon/robustness bugs in vertex gen & culling | High | Phase 0 spike first; differential tests; fixed epsilon in map units; exact-ish predicates only if corpus fails |
| Scopa overlap reads as fragmentation | Medium | Differentiate loudly (entity framework + analysis); credit prior art in README; upstream trivial fixes |
| Unity importer API churn | Low–Med | Unity 6 LTS only; importer surface is stable |
| Scope creep into Q2/Q3 patches, VMF, BSP | High (self-inflicted) | Non-goals section is a contract; park requests in a post-v1 board |
| Texture licensing in samples | Low | Free/prototype texture sets only, license file in repo |

## 9. Repository layout

```
slipgate/
├─ src/
│  ├─ Slipgate.Core/            # parsers, AST, writer (netstandard2.1 + net10.0)
│  ├─ Slipgate.Geometry/        # managed geometry kernel (netstandard2.1 + net10.0)
│  ├─ Slipgate.Analysis/        # flow graph + validators (graph library to be decided)
│  ├─ Slipgate.Cli/             # dotnet tool: parse|stats|lint|export-fgd (net10.0)
│  └─ Slipgate.Generators/      # Roslyn source generator (entity binding; netstandard2.0)
├─ unity/
│  ├─ com.lgamorim.slipgate/    # UPM package (importer, Burst kernel, editor UX)
│  └─ Slipgate.TestProject/     # Unity project the package's tests run in
├─ test/                        # UnitTests + IntegrationTests projects; corpus/ holds maps, golden files, differential harness
├─ bench/                       # BenchmarkDotNet projects
├─ samples/                     # URP arena sample + free textures
└─ docs/
```

CI: GitHub Actions — dotnet test matrix, Unity license runner for importer tests (GameCI), corpus differential job, `slipgate lint` self-check on sample maps.

## 10. First three actions

1. Run Phase 0 this week: corpus of 3 maps, parser skeleton, OBJ dump, Blender screenshot in the README from day one.
2. Register the repo (`lgamorim/slipgate`) with disciplined metadata — description, topics (`unity`, `trenchbroom`, `quake`, `level-design`), and a positioning-honest README stub.
3. At the start of each phase, create its GitHub milestone with the exit criterion copied from §6 and the composing M-numbers listed in the description, so agentic sessions have crisp targets.
