---
paths:
  - "unity/**"
---
# Unity package rules (com.lgamorim.slipgate)

- Scale conversion (default 32 map units = 1 m) happens only at mesh emit, configured on the importer asset.
- URP is the first-class target; HDRP/BiRP support goes through the material-resolver interface, never inline branching.
- Entity binding: the source generator is the primary path, reflection the fallback — both must pass the same test suite.
- Colliders: one convex MeshCollider per brush by default; merged concave is opt-in for static worldspawn only.
