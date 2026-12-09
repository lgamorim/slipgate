# Overlay — Unity engine

Add when the project has C# the Unity Editor compiles — a Unity game, or the
Unity side of a package. These rules govern that code; plain .NET projects in
the same repo follow core unchanged.

- This module and the Unity archetype imported with it, if any —
  `archetype/unity-game.md` or `archetype/unity-package.md` — describe
  Unity `6.7` LTS (editor `6000.7`), the latest Unity LTS release. No
  earlier release is supported: code calls that release's APIs directly,
  with no back-compat shim. A project whose editor is a newer release —
  `m_EditorVersion` in `ProjectSettings/ProjectVersion.txt` of the Unity
  project the repo builds and tests in — keeps to those modules and,
  where they prescribe nothing else, may call an API that release adds.
  An API that release marks obsolete is replaced as that release's
  Scripting API directs. Where that release changes an API or behavior
  one of those modules names, the change that meets the difference
  records it in a path-scoped rule whose `paths:` list of globs matches
  the files the replaced statement governs, in the file where
  `core/workflow-core.md` has a project's own rule go. That rule replaces the
  module's statement only for the difference it records. A difference
  that touches nothing those modules name owes no record.
- IL2CPP compatibility is a requirement, not a nice-to-have.
- Code reached only through reflection is marked `[Preserve]`, so managed code
  stripping keeps it; use `link.xml` only for types in assemblies you cannot
  annotate.
- Every script folder belongs to an assembly definition (`.asmdef`). Code
  referencing the `UnityEditor` namespace lives in an assembly whose only
  included platform is Editor — Editor scripts are not available in player
  builds.
- Compiler arguments — `-nullable:enable` and `-warnaserror` — live in
  `csc.rsp` at the root of the `Assets/` folder of the Unity project the repo
  builds and tests in (for a package, the project its tests run in), never in
  Player Settings' Additional Compiler Arguments, since an argument defined in
  both can cause errors. Install `Microsoft.Unity.Analyzers` in that project
  as a DLL labelled `RoslynAnalyzer`, with no platform enabled in its
  import settings, in `Assets/Microsoft.Unity.Analyzers/`, with no
  `.asmdef` in that folder or directly in `Assets/`, and put a
  `Default.ruleset` at that `Assets/` root
  raising `UNT0007`, `UNT0008`, `UNT0023`, and `UNT0029` from
  their default `Info` to `Warning`, so the Editor compile reports its
  diagnostics and `-warnaserror` fails on them. Placed so, all three
  reach the assemblies that `.asmdef` files define, under `Assets/` and
  in a package referenced by local path; an analyzer DLL in an
  `.asmdef`'s folder or anywhere below it analyzes only that assembly
  and those that reference it.
  The build gate for this code is a zero-warning Editor compile; core's
  `EnforceCodeStyleInBuild` and `dotnet format` gates apply to SDK-style
  projects only.
- A project created with this release has domain reload on entering
  Play mode disabled, so a static keeps its value from one Play session
  to the next. The Editor's own analyzer reports a static field,
  auto-property, or event that can carry state across sessions —
  `UAL0010` on its type and `UAL0013` on the member — as a warning,
  which `-warnaserror` fails on. A member it reports carries
  `[AutoStaticsCleanup]` (`Unity.Scripting.LifecycleManagement`), which
  resets it each time play starts, before a `SubsystemRegistration`
  method or any `Awake` runs; the member's type, and each type that
  contains that type, is then `partial`. Where the compile then
  reports `UAL0011`, or `CS8785` naming
  `AutoStaticsCleanupCodeGenerator`, Unity cannot reset the member,
  and the change asks the maintainer how to change the member. A
  reported member carries `[NoAutoStaticsCleanup]` instead, which
  leaves its value alone, in two cases only: its type resets it in a
  method that carries `[RuntimeInitializeOnLoadMethod]` with
  `RuntimeInitializeLoadType.SubsystemRegistration`, or an archetype
  imported with this module names it. The analysis is never turned off.
- A value whose type derives from `UnityEngine.Object` is null-checked with
  `== null` or `!= null`. Never `is null`, `is not null`, `?.`, `??`, or
  `??=`: they bypass Unity's overloaded equality and treat a destroyed
  object as alive. Never its implicit `bool` either: it honors destruction
  but is a second spelling of the same check. Core's pattern-matching
  preference does not extend to these checks; the analyzers flag each
  bypassing form (`UNT0007`, `UNT0008`, `UNT0023`, `UNT0029`).
- State the Inspector edits or a scene, prefab, or asset stores is a
  `[SerializeField] private` field — never a public field, and never an
  auto-property marked `[field: SerializeField]`, whose backing field the
  compiler generates and names rather than the code declaring it. A
  property, record, or `readonly` or `static` field is not serialized
  at all, and a dictionary is serialized only as a field whose declared
  type is `Dictionary<TKey, TValue>` itself. Core's "prefer records /
  `readonly`" applies to the types Unity does not serialize. A
  serialized field is renamed only together
  with `[FormerlySerializedAs("oldName")]`. A field typed as an interface or
  abstract class whose values are `[Serializable]` plain classes carries
  `[SerializeReference]`; a field whose values derive from
  `UnityEngine.Object` — assets, components — never does, since Unity already
  serializes it as a reference.
- The Unity Editor compiles C# `9.0`: code uses no language feature
  newer than that. Each of these is a compile error: a file-scoped
  namespace, `global using`, `record struct`, a constant interpolated
  string, a raw string literal, a `required` member, a list pattern, a
  primary constructor on a type that is not a record, and a collection
  expression. Namespaces are therefore block-scoped: core's file-scoped
  namespace rule does not apply to this code, and an `.editorconfig`
  that covers this code sets
  `csharp_style_namespace_declarations = block_scoped` for it. Of
  C# `9.0` itself, Unity does not support covariant return types or
  module initializers.
- Records and `init` setters compile only when the assembly declares
  `System.Runtime.CompilerServices.IsExternalInit`; each assembly that uses
  them declares it once, as an `internal static class`.
- Immutable data created by code the per-frame rule below covers is a
  `struct`, never a record: a C# `9.0` record is a reference type, so
  creating one allocates, and `record struct` needs C# `10`. Core's
  "prefer records" does not extend to that data.
- `Awake` initializes the component's own state and sets up its references,
  caching in fields the `GetComponent` results for components on its own
  GameObject; `Start` runs any setup that reads another object's state —
  every `Awake` finishes before any `Start`, and `Awake` order across objects
  is not deterministic. Subscriptions made in `OnEnable` are removed in
  `OnDisable`. Physics work — forces, Rigidbody movement — runs in
  `FixedUpdate`.
- Input is read only in `Update` or in an Input System callback. Code
  that needs it anywhere else — `FixedUpdate`, `LateUpdate`, an
  `async` method — uses a field that `Update` or the callback
  stored it in. `FixedUpdate` is where reading it breaks: it runs zero,
  one, or several times per frame, so a press read there can be missed
  or seen twice. A one-shot press or release is latched: the field is
  set when it arrives, a frame without one leaves the field set, and
  only the code that consumes it clears it, once it has acted on it.
  The Input System's Update Mode stays at its default, Process Events
  In Dynamic Update, which this rule assumes.
- An asynchronous method — one marked `async`, or one that returns a
  `Task` or an `Awaitable`, generic or not, without the keyword — takes
  its return type from the type that declares it. A type deriving from
  `MonoBehaviour` declares `Awaitable` or `Awaitable<T>`, message
  methods included (`async Awaitable Start()`). Every other type
  declares `Task` or `Task<T>` — a plain class or struct, an interface,
  a `ScriptableObject` too. Tests and fakes of such code are written
  against `Task`: the Test Framework accepts it as a test's return type
  and does not accept `Awaitable`, and it has a completed instance to
  return, `Task.CompletedTask`, where `Awaitable` has none. Unity's
  Manual counts an allocation on every call to a `Task`-returning
  method, so code the per-frame rule below covers makes no such call.
  A method
  that implements an interface member or overrides a base member
  returns what that member declares, so a component implementing an
  interface returns `Task` from it. Either kind awaits the other: an
  `async Task` method may await `Awaitable.NextFrameAsync`, and an
  `async Awaitable` method a `Task`. No method is `async void`.
  A message method keeps
  the predefined name Unity documents for it, so core's `Async` suffix does
  not apply to it. Write an `IEnumerator` coroutine only where an API other
  than `StartCoroutine` requires one: a `[UnityTest]`, `[UnitySetUp]`,
  `[UnityTearDown]`, `[UnityOneTimeSetUp]`, or `[UnityOneTimeTearDown]`
  method, written only when the method yields a
  `UnityEngine.TestTools` instruction — `EnterPlayMode`,
  `ExitPlayMode`, `RecompileScripts`, `WaitForDomainReload`, or a
  custom `IEditModeTestYieldInstruction`.
  Every other test that spans frames or waits for time is
  `[Test] async Task`, awaiting
  `Awaitable.NextFrameAsync` or `Awaitable.WaitForSecondsAsync` instead of
  yielding. Never await one `Awaitable` instance twice — Unity pools them.
  Work owned by a component is cancelled with `destroyCancellationToken`,
  read into a local at the top of the method.
- Logic that depends on time — elapsed or absolute — takes it as a
  parameter, read from `Time.deltaTime`, `Time.fixedDeltaTime`, or
  `Time.time` at the component boundary. This replaces core's
  `TimeProvider`, which none of Unity's API compatibility levels
  includes.
- Code Unity runs every frame or every physics step — `Update`, `LateUpdate`,
  `FixedUpdate`, `OnGUI`, the `OnCollisionStay`/`OnTriggerStay` family, a
  coroutine body, and everything they call — allocates no managed memory: no
  LINQ, closures capturing variables, boxing, string concatenation or
  interpolation, or new arrays and collections. Physics queries fill a
  caller-owned buffer (`Physics.*NonAlloc`; the `Physics2D` overloads taking
  a results array or `List`). Objects that per-frame code creates come from
  a `UnityEngine.Pool.ObjectPool<T>`.
- Reading `Renderer.material` or `Renderer.materials` makes Unity
  instantiate a copy of each material for that renderer, and the code
  that read it owns the copies: it keeps them in a field and destroys
  each with `Object.Destroy` in `OnDestroy`. Code that only reads a
  material's values reads `Renderer.sharedMaterial` or
  `sharedMaterials`, which instantiate no material, and never writes
  through them: a write changes the material asset for every renderer
  that uses it.
- Testing: EditMode tests drive core's TDD loop; behavior that needs the
  lifecycle, physics, or a loaded scene is tested in PlayMode tests, which
  play the role of `.IntegrationTests`. Core's "run `dotnet test`" means
  running both platforms through the Unity CLI
  (`-batchmode -runTests -testPlatform EditMode|PlayMode -testResults <path>`,
  without `-quit`). Async tests return `Task`, the return type the Test
  Framework documents for them. CI runs them headless (e.g. GameCI); never
  add tests that require manual interaction.
- A test reaches an `internal` type or member through
  `[assembly: InternalsVisibleTo("<TestAssembly>")]`; nothing is made
  `public` for a test. The assembly under test declares the attribute
  once for every test assembly that references it, in an
  `AssemblyInfo.cs` beside its `.asmdef`.
- A test fails when Unity logs an error, an assertion, or an exception
  the test did not expect, and that default stays: no test sets
  `LogAssert.ignoreFailingMessages`. A log the code under test is meant
  to produce is declared with `LogAssert.Expect`, giving its `LogType`
  and message, before that code runs.
- A test destroys every `UnityEngine.Object` created while it runs, by
  its own code or by the code under test, in `[TearDown]`, with
  `Object.DestroyImmediate` on both platforms. The
  Test Framework removes nothing between tests; `Object.Destroy` logs
  an error in an EditMode test and, in a PlayMode test, destroys the
  object only after the current frame's update, so a test that starts
  in the same frame still finds it.
- A PlayMode test creates the objects it needs — a `GameObject` with
  the components under test, or an instance of the prefab under test —
  and loads no scene that ships in a player.
- A `float`, `Vector2`, `Vector3`, `Vector4`, `Quaternion`, or `Color`
  is asserted equal through the `UnityEngine.TestTools.Utils` comparer
  named for it — `FloatEqualityComparer`, `Vector2EqualityComparer`,
  `Vector3EqualityComparer`, `Vector4EqualityComparer`,
  `QuaternionEqualityComparer`, `ColorEqualityComparer` — never a bare
  `Is.EqualTo` and never a `…ComparerWithEqualsOperator`:
  `Is.EqualTo(expected).Using(Vector3EqualityComparer.Instance)`.
  `Instance` carries the comparer's default tolerance, which stands
  unless the task or a path-scoped rule gives another; that one is
  passed to the comparer's constructor.
- A test carries `[Category("Slow")]` only when the task or the
  maintainer says so; an author who thinks a test is slow asks. Every
  run core requires of a change — after each change and before the work
  is declared finished — adds `-testCategory "!Slow"` to the CLI
  arguments above. A change that adds or alters a `Slow` test also runs
  `-testCategory "Slow"` before it is declared finished. In CI, the job
  a change triggers passes `-testCategory "!Slow"` and a scheduled job
  passes `-testCategory "Slow"`.
- `[SetUp]` and `[TearDown]` methods that wait for frames or time are
  `async Task`, as tests are; the Test Framework awaits them. Setup or
  teardown that yields one of the instructions the async rule above
  names is instead an `IEnumerator` method carrying `[UnitySetUp]` or
  `[UnityTearDown]`, or `[UnityOneTimeSetUp]` or
  `[UnityOneTimeTearDown]` when it runs once for the fixture.
- A test that yields `EnterPlayMode`, or whose `[UnitySetUp]` does, has
  a `[UnityTearDown]` that yields `ExitPlayMode` while
  `EditorApplication.isPlaying` is `true`: a failing assertion skips the
  rest of the test's body, so an exit there is not enough. The body may
  also yield `ExitPlayMode` wherever it leaves Play mode — at its end,
  or before it checks state after leaving; the teardown then finds the
  Editor out of Play mode and yields nothing. A fixture whose
  `[UnityOneTimeSetUp]` yields `EnterPlayMode` has a
  `[UnityOneTimeTearDown]` that yields `ExitPlayMode` under the same
  condition. `ExitPlayMode` throws
  when the Editor is not in Play mode, and the next `EnterPlayMode`
  throws when it still is.
- Keep the default Force Text asset serialization and Visible Meta Files
  modes. Commit every asset together with its `.meta` file, which holds the
  ID references resolve through, and move or rename assets inside the Editor.
  Never commit `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, player
  build output, or the IDE-generated `.csproj`/`.sln` files.
- Never hand-edit a file Unity serializes as YAML (its first line is
  `%YAML`): scenes, prefabs, and other assets. Change it in the Editor or
  through an Editor script, and resolve its merge conflicts with
  UnityYAMLMerge.
