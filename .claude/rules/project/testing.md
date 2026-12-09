---
paths:
  - "test/**"
---
# Test projects (what goes where)

- A test that reads `test/corpus/` — a golden-file, corpus, or func_godot differential test — lives in `test/<ProjectName>.IntegrationTests/`: the corpus on disk is the real dependency `archetype/library.md` reserves that project for.
- A test in `test/<ProjectName>.UnitTests/` reads no file; its fixture is an inline string.
