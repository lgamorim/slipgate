---
paths:
  - "src/Slipgate.Geometry/**"
  - "test/Slipgate.Geometry.UnitTests/**"
  - "test/Slipgate.Geometry.IntegrationTests/**"
  - "unity/**/Burst/**"
---
# Geometry rules (Slipgate.Geometry + Burst backend)

- Epsilon is 1e-4 in map units, defined once in `Slipgate.Geometry.Epsilons`. Never introduce local epsilon constants.
- Winding order: counter-clockwise viewed from the face-normal side (Quake convention). Unity emit flips exactly once, at emit.
- Special texture names (`clip`, `skip`, `trigger`, `origin`) route through `FaceClassifier`; never special-case them elsewhere.
- The managed backend is the correctness oracle. Never change Burst behavior without a matching oracle-parity test in the same PR.
- Burst code and its oracle-parity tests live in folders named `Burst` under `unity/`, so this file governs both.
- A Unity test that compares geometry passes the epsilon from `Slipgate.Geometry.Epsilons` to the `UnityEngine.TestTools.Utils` comparer's constructor, never the comparer's default tolerance.
- Every geometry change runs the golden corpus and the property suite (closed/manifold meshes, planar convex windings).
- Differential tests against func_godot output are the acceptance bar — do not weaken tolerances to make them pass; investigate instead.
