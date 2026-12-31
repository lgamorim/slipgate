---
paths:
  - "test/**"
---
# Test projects (what goes where)

- A test that reads `test/corpus/` — a golden-file, corpus, or func_godot differential test — lives in `test/<ProjectName>.IntegrationTests/`: the corpus on disk is the real dependency `archetype/library.md` reserves that project for.
- A test in `test/<ProjectName>.UnitTests/` reads no file; its fixture is an inline string.
- Every test project under `test/` uses NUnit and asserts through its constraint model (`Assert.That`), which the Unity Test Framework shares.
- A test method carries no `Async` suffix, an `async` one included: its name is `Should_ExpectedOutcome_When_Scenario`. Any other `async` method under `test/` keeps the suffix. `.editorconfig` does not check the suffix there, because it cannot tell a test method from a helper.
