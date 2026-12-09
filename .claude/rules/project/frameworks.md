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
- `Slipgate.Cli` is a `dotnet tool`, not a library: it claims `net10.0` only, and the `netstandard2.1` rule of `archetype/unity-package.md` does not bind it.
- `Slipgate.Generators` is a Roslyn source generator, and the compiler loads a generator only when it targets `netstandard2.0`: it claims `netstandard2.0` only, in place of the `netstandard2.1` claim `archetype/unity-package.md` gives every `src/` library.
