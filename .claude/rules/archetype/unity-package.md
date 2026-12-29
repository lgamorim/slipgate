# Archetype — Unity package

For Unity packages and the C# libraries that feed them. Compose with the five
core rules plus `archetype/library.md` for the engine-agnostic projects and
`overlays/unity-engine.md` for the package's Unity side.

- Ship the Unity side as a UPM package under `unity/com.<org>.<package>/`; keep
  engine-agnostic logic in plain `src/` libraries with zero Unity dependencies.
- A project under `src/` is one of three kinds. An **executable** sets
  `OutputType` to `Exe` or `WinExe`, or sets `PackAsTool`. A **compiler
  extension** declares a Roslyn analyzer or source generator: a type
  that derives from `DiagnosticAnalyzer` or implements
  `IIncrementalGenerator` or `ISourceGenerator`. Every other project is
  a **`src/` library**, and a rule below that names a `src/` library
  binds no project of the other two kinds.
- Each `src/` library claims `netstandard2.1`. Unity supports a managed
  plug-in built for .NET Standard under either API compatibility level —
  the default level is .NET Standard `2.1` — and none built for
  .NET Core, the framework of `net5.0` and every later `net` TFM. This
  archetype makes that claim, not the maintainer: `netstandard2.1` is in
  each `src/` library's `TargetFrameworks` from the change that creates
  the library, and stays there while the repo imports this archetype — a
  stated exception to the rule of `archetype/library.md` that a TFM is
  added or removed on the maintainer's instruction alone. That rule
  governs every other TFM of a `src/` library, and the rest of
  `library.md` binds the `netstandard2.1` build unchanged. The
  maintainer names one test TFM for it, which the test projects of every
  `src/` library target; the change that creates the first `src/`
  library asks for it.
- A compiler extension claims `netstandard2.0` and no other TFM, and
  this archetype makes that claim as it makes the one above: the
  project's `TargetFrameworks` lists `netstandard2.0` alone from the
  change that creates it. `Microsoft.CodeAnalysis.Analyzers` reports
  (`RS1041`) a type marked `[DiagnosticAnalyzer]` or `[Generator]` in
  a project built for `netstandard2.1` or for a `net` TFM, and Unity's
  Manual has a source generator target .NET Standard `2.0`. The rest
  of `library.md` binds that build unchanged, its rule on a test TFM
  included: the change that creates the project asks the maintainer
  for one.
- An executable never ships in the UPM package, and this archetype
  claims no TFM for it. The maintainer names its TFMs, and the change
  that creates it asks for them. An executable that sets `PackAsTool`
  is a packed project, and those TFMs are its claims under
  `archetype/library.md`. Any other executable sets `IsPackable` to
  `false` and is no packed project: `dotnet pack` would otherwise make
  a package of it.
- A `netstandard2.1` build compiles as C# `8.0` unless its project says
  otherwise, and core's file-scoped namespaces need C# `10`. The repo's
  `Directory.Build.props` therefore sets `LangVersion` to the C# version
  the maintainer names: the change that creates the first project under
  `src/` asks for it, and it changes on the maintainer's instruction
  alone. A positional record or an `init` accessor needs the type
  `System.Runtime.CompilerServices.IsExternalInit`, which `net5.0` and
  every later `net` TFM include and no other TFM does; a project under
  `src/` that uses one and targets a TFM without the type declares it
  once, as an `internal static class` inside
  `#if !NET5_0_OR_GREATER`. A project under `src/` uses no other
  language feature that fails to compile for a TFM it targets, and
  declares no other type to make one compile.
- A `src/` library never uses `TimeProvider`. Its `netstandard2.1`
  build would take the type from the `Microsoft.Bcl.TimeProvider`
  package, whose assembly would then have to ship in the UPM package.
  Logic that depends on time — elapsed or absolute — takes it as a
  parameter, as `overlays/unity-engine.md` requires of the code the
  Editor compiles.
  For `src/` libraries this replaces core's rule to abstract time
  behind `TimeProvider`, and leaves the `Microsoft.Bcl.TimeProvider`
  rule of `archetype/library.md` nothing to bind.
- The package's tests run in a Unity project at
  `unity/<PackageName>.TestProject/`, which references the package by local
  path — `"file:../../com.<org>.<package>"`, relative to its `Packages/`
  folder — in `Packages/manifest.json`. The overlay's `Default.ruleset`
  and analyzer DLL go in that project, placed as the overlay says.
- The overlay's `csc.rsp` beside each of the package's `.asmdef` files
  ships in the package: no `.npmignore` entry or packing step leaves it
  out, so the package's assemblies carry its nullable annotations
  wherever it is compiled.
- CI builds an IL2CPP player of the test project besides running the tests,
  since the Editor compile never exercises IL2CPP.
- When a hot path has a native/Burst backend, keep a managed reference
  implementation as the correctness oracle; the two must agree under parity
  tests added in the same PR.
- Prefer differential/golden-corpus tests against a trusted reference over
  hand-picked assertions for geometry/asset pipelines; never weaken tolerances
  to make them pass — investigate instead.
