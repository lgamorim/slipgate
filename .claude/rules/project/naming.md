---
paths:
  - "**/*.cs"
  - ".editorconfig"
---
# Naming (what the coding standard leaves open)

- An `internal static readonly` field is constant-like and stays PascalCase, as `core/coding-standards.md` has a `private static readonly` one.
- A `[ThreadStatic]` field takes the `t_` prefix Microsoft's conventions give it. `.editorconfig` cannot match on an attribute and reports the field under its `s_` rule, so the declaration turns `IDE1006` off around itself, with a comment saying why.
