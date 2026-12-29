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
  a `csc.rsp` that holds both, in the folder of each `.asmdef` the repo
  holds that is not part of third-party content: the change that adds
  an `.asmdef` adds its `csc.rsp`. That file applies to its own
  assembly alone, not to one whose `.asmdef` sits in a subfolder or to
  one that references it. No `csc.rsp` at the root of `Assets/` holds
  either argument: a file there reaches every assembly the project
  compiles from source that has no `csc.rsp` of its own, packages
  included, and `com.unity.ugui` fails to compile under both. Neither
  goes in Player Settings' Additional Compiler Arguments, since an
  argument defined there and in a `csc.rsp` can cause errors. Install
  `Microsoft.Unity.Analyzers` in the Unity project the repo builds and
  tests in (for a package, the project its tests run in)
  as a DLL labelled `RoslynAnalyzer`, with no platform enabled in its
  import settings, in `Assets/Microsoft.Unity.Analyzers/`, with no
  `.asmdef` in that folder or directly in `Assets/`, and put a
  `Default.ruleset` at that `Assets/` root
  raising `UNT0007`, `UNT0008`, `UNT0023`, and `UNT0029` from
  their default `Info` to `Warning`, so the Editor compile reports its
  diagnostics and `-warnaserror` fails on them. Placed so, the DLL and
  the ruleset reach the assemblies that `.asmdef` files define, under
  `Assets/` and in a package referenced by local path; an analyzer DLL
  in an `.asmdef`'s folder or anywhere below it analyzes only that
  assembly and those that reference it.
  The build gate for this code is the Editor compile, which those
  `csc.rsp` files make fail on any warning in their assemblies; a
  warning in an assembly with no such file — a package's, or one in
  third-party content — fails nothing. Core's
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
  leaves its value alone, in three cases only: its type resets it in a
  method that carries `[RuntimeInitializeOnLoadMethod]` with
  `RuntimeInitializeLoadType.SubsystemRegistration`; it is a
  `static readonly` field or a get-only auto-property whose value
  nothing modifies, the state of an object and the contents of a
  collection it holds included, in whichever assembly it sits; or an
  archetype imported with this module names it. The analysis is never
  turned off.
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
  in the same frame still finds it. In a fixture where a test yields
  `EnterPlayMode`, or the `[UnitySetUp]` does, every test destroys
  them instead in the `[UnityTearDown]` the rule on `EnterPlayMode`
  below requires, after that method's two steps, which yield nothing
  after a test that did not enter Play mode. `[TearDown]` runs before
  `[UnityTearDown]`, with the Editor still in Play mode after a test
  that entered it, and a GameObject that was in the scene when Play
  mode was entered and is destroyed before the exit completes is in
  the scene again after it.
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
  a `[UnityTearDown]` that leaves Play mode in two steps: it yields
  `ExitPlayMode` if `EditorApplication.isPlayingOrWillChangePlaymode`
  is `true`, then yields `null` while `EditorApplication.isPlaying` is
  `true`. A failing assertion skips the rest of the test's body, so an
  exit there is not enough. Where the body leaves Play mode itself — at
  its end, or before it checks state after leaving — it takes the same
  two steps; the teardown then finds both properties `false` and yields
  nothing. A fixture whose `[UnityOneTimeSetUp]` yields `EnterPlayMode`
  has a `[UnityOneTimeTearDown]` that takes the same two steps.
  `ExitPlayMode` throws when `isPlayingOrWillChangePlaymode` is
  `false`, and `EnterPlayMode` throws when `isPlaying` is `true`. Once
  code has set `isPlaying` to `false`, `isPlayingOrWillChangePlaymode`
  reads `false` at once and `isPlaying` stays `true` until the exit
  completes: the first step then yields nothing, and the second waits
  the exit out. Domain reload on entering Play mode stays disabled, as
  a project created with this release has it: in Project Settings'
  Editor tab, under Enter Play Mode Settings,
  `When entering Play Mode` is `Reload Scene only`, the default, or
  `Do not reload Domain or Scene`. This rule and the rule above on
  destroying objects assume it. With domain reload enabled, where a
  test's body yields `EnterPlayMode`, the Test Framework runs
  `[SetUp]` a second time after the reload, in Play mode, and the
  objects its first run created stay in the scene after the exit with
  no field holding them, where the tests that follow find them.
  Domain reload is disabled where `ProjectSettings/EditorSettings.asset`
  of the Unity project the repo builds and tests in holds
  `m_EnterPlayModeOptionsEnabled: 1` with `m_EnterPlayModeOptions: 1`,
  as a project created with this release does, or with
  `m_EnterPlayModeOptions: 3`, scene reload being disabled too. Where
  the file holds neither pair, a change that would add a yield of
  `EnterPlayMode` first asks the maintainer.
- Keep the default Force Text asset serialization and Visible Meta Files
  modes. Commit every asset together with its `.meta` file, which holds the
  ID references resolve through, and move or rename assets inside the Editor.
  Never commit `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, player
  build output, or the IDE-generated `.csproj`/`.sln` files.
- Never hand-edit a file Unity serializes as YAML (its first line is
  `%YAML`): scenes, prefabs, and other assets. Never hand-edit a
  `.meta` file either: it holds its asset's import settings as well
  as the asset's ID. Change either kind of file in the Editor or
  through an Editor script. No `.meta` file is written by hand. One
  that comes with its file or folder from outside the project, or
  from the repository's history, is committed as it came. A copy of
  a file or a folder the project holds is made without its `.meta`.
  Where a change adds a file or a folder Unity imports that then has
  none, it commits the `.meta` the Editor creates for it on import.
- A merge conflict in a file the rule above covers is never resolved
  by editing the file's text. `.gitattributes` routes `*.unity` and
  `*.prefab`, and no other pattern, to a merge driver named
  `unityyamlmerge`, which runs UnityYAMLMerge, the tool the Editor
  ships. Git reads a driver's command from its configuration, which
  no commit carries: each clone holds the command as
  `merge.unityyamlmerge.driver` in its own configuration, never the
  global one, and the command runs the UnityYAMLMerge of the editor
  installation whose version is `m_EditorVersion` in
  `ProjectSettings/ProjectVersion.txt` of the Unity project the repo
  builds and tests in. A clone that does not define the driver merges
  a scene or a prefab as text and reports nothing. Before a merge, a
  rebase, a cherry-pick, a revert, or a `git stash apply` or
  `git stash pop`, the change therefore runs
  `git config --local --get merge.unityyamlmerge.driver` in the clone
  in either of two cases: the operation's incoming commits change a
  `*.unity` or `*.prefab` file, or the working tree or the index holds
  an uncommitted change to one, an untracked file not counting. Where it
  prints nothing, or a driver command that does not run that installation's
  UnityYAMLMerge with exactly the arguments this rule gives, the change sets
  the driver's command in that configuration. The incoming commits are the
  ones a merge brings in that the current branch lacks, the ones a rebase
  replays, the ones a cherry-pick picks, the ones a revert reverts,
  and the stash entry a `git stash apply` or `git stash pop` applies,
  which is a commit. A commit changes a file where the file differs
  between that commit and any one of its parents, so a change that a
  later incoming commit undoes still counts. A stash entry is judged against
  its first parent alone, the commit it was made on. Git runs the driver for
  a file only where both sides of the operation changed it, and a
  rebase that stashes an uncommitted change applies it again as one
  side. Where a merge, a rebase, or a cherry-pick all the same leaves
  conflict markers in a scene or a prefab, the change aborts it, sets
  the command, and repeats it. Where the command is to be set and the
  machine holds no installation of that editor version, the change
  does not run or repeat the operation: it first asks the maintainer.
  The driver's command is the tool's path followed by
  `merge -h -p --fallback none --force %O %B %A %A`, and nothing
  else. The second `%A` is where the tool writes the merge: without
  it the tool prints the merge and leaves the file as it was.
  `--force`: Git hands a merge driver files with no extension, and
  without it the tool merges no file whose name does not end in
  `.unity` or `.prefab`. `--fallback none`: without it the tool hands
  a conflict to another merge tool, and where it finds none it writes
  no file, so the other side's changes that do not conflict are lost.
  `-h`: without it the tool reports an error in a dialog and waits
  there. `-p`: for a value in conflict the file then holds the one
  from the side Git passes as `%B`. No other file goes through the
  tool: it cannot read a `.meta` file, and with `--force` it can keep
  both sides' values of one material property and report no conflict.
  Where UnityYAMLMerge reports a conflict in a scene or a prefab, it
  has merged the changes that do not conflict: the change asks the
  maintainer which side's value stands for each conflict reported and
  sets that value in the Editor or through an Editor script. A
  conflict Git reports in any other such file is resolved by taking
  one side's file whole and making the other side's change again in
  the Editor or through an Editor script. Git's index holds the file
  at three stages while it is in conflict: stage `1` is the version
  Git took as the base of both sides, stage `2` the side Git calls
  `ours`, and stage `3` the side it calls `theirs`. The side taken
  is the one whose stage differs from stage `1` in more lines, the
  added and the removed lines `git diff --numstat` reports between
  the two stages counted together. Where the file has no stage `1`,
  each side's count is the number of lines its stage holds. Where
  the two counts are equal, the side taken is stage `2`. Where both
  sides changed the same value, the change first asks the maintainer
  which stands. Neither procedure applies to a file the rule above
  covers that is in conflict with no stage `2` or no stage `3`, a
  scene or a prefab included, and one with stage `1` alone included,
  whatever Git or UnityYAMLMerge has written for it: no count is
  taken and no value is asked for. The change first asks the
  maintainer what becomes of the file, naming the stages it has, and
  does what the answer says.
