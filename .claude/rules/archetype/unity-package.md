# Archetype — Unity package

For Unity packages and the C# libraries that feed them. Compose with the five
core rules plus `archetype/library.md` for the engine-agnostic projects and
`overlays/unity-engine.md` for the package's Unity side.

- Ship the Unity side as a UPM package under `unity/com.<org>.<package>/`; keep
  engine-agnostic logic in plain `src/` libraries with zero Unity dependencies.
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
- A `netstandard2.1` build compiles as C# `8.0` unless its project says
  otherwise, and core's file-scoped namespaces need C# `10`. The repo's
  `Directory.Build.props` therefore sets `LangVersion` to the C# version
  the maintainer names: the change that creates the first `src/` library
  asks for it, and it changes on the maintainer's instruction alone. A
  positional record or an `init` accessor needs the type
  `System.Runtime.CompilerServices.IsExternalInit`, which `net5.0` and
  every later `net` TFM include and no other TFM does; a `src/` library
  that uses one declares it once, as an `internal static class` inside
  `#if !NET5_0_OR_GREATER`. A `src/` library uses no other language
  feature that fails to compile for a TFM it claims, and declares no
  other type to make one compile.
- A `src/` library never uses `TimeProvider`. Its `netstandard2.1`
  build would take the type from the `Microsoft.Bcl.TimeProvider`
  package, whose assembly, and the one that assembly depends on, would
  then have to ship in the UPM package. Logic that depends on time —
  elapsed or absolute — takes it as a parameter, as
  `overlays/unity-engine.md` requires of the code the Editor compiles.
  For `src/` libraries this replaces core's rule to abstract time
  behind `TimeProvider`, and leaves the `Microsoft.Bcl.TimeProvider`
  rule of `archetype/library.md` nothing to bind.
- The package's tests run in a Unity project at
  `unity/<PackageName>.TestProject/`, which references the package by local
  path — `"file:../../com.<org>.<package>"`, relative to its `Packages/`
  folder — in `Packages/manifest.json`. The overlay's `csc.rsp`,
  `Default.ruleset`, and analyzer DLL go in that project, placed as the
  overlay says.
- CI builds an IL2CPP player of the test project besides running the tests,
  since the Editor compile never exercises IL2CPP.
- When a hot path has a native/Burst backend, keep a managed reference
  implementation as the correctness oracle; the two must agree under parity
  tests added in the same PR.
- Prefer differential/golden-corpus tests against a trusted reference over
  hand-picked assertions for geometry/asset pipelines; never weaken tolerances
  to make them pass — investigate instead.
