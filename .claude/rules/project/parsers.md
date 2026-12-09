---
paths:
  - "src/Slipgate.Core/**"
  - "test/Slipgate.Core.UnitTests/**"
  - "test/Slipgate.Core.IntegrationTests/**"
  - "test/corpus/**"
---
# Parser rules (Slipgate.Core)

- AST is immutable and stays in **map units**; no scale conversion here, ever.
- Hand-rolled span-based parsing only — no regex on hot paths.
- Preserve TrenchBroom's `_tb_*` entity properties (`_tb_type`, `_tb_name`, `_tb_id`, `_tb_group`, …); they drive group/layer hierarchy downstream.
- Every new parser edge case gets a minimal `.map` fixture in `test/corpus/` in the same PR.
- The writer must round-trip: parse→write→parse identity (modulo formatting) is a property test, not an aspiration.
