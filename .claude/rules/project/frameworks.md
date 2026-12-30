---
paths:
  - "src/**"
  - "test/**"
  - "bench/**"
  - "Directory.Build.props"
---
# Target frameworks (what each project claims)

- `Slipgate.Core` and `Slipgate.Geometry` claim `netstandard2.1` and `net10.0`.
- `Slipgate.Analysis` claims `netstandard2.1`, as `archetype/unity-package.md` has every `src/` library do; its other claims are settled with the choice of its graph library, at Phase 5 planning.
- `Slipgate.Cli` is a `dotnet tool`: it claims `net10.0` only.
- The test TFM for `Slipgate.Generators`' `netstandard2.0` build is `net10.0`.
- The test TFM for the `netstandard2.1` build of every `src/` library is `net8.0`.
- `Directory.Build.props` sets `LangVersion` to `14.0`.
