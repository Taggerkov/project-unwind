# Architecture choices for the simulation logic of a small 2D one-versus-one fighting game in Unity

Reading note: findings marked **(fetched)** come from a page I read in full; **(snippet)** means I saw only a search-result summary and the page should be opened before quoting. I did not locate GDC talks, measured small-scale Burst numbers or an authoritative .NET statement on float determinism; these appear under Gaps.

## 1. What fighting game engineers recommend (deterministic core, plain-data state, pure step, snapshot and restore)

### Takeaway
The rollback literature agrees on one shape: a fully deterministic simulation, all game state isolated in one saveable structure, a fixed step that advances from inputs alone and can run without rendering, and presentation deferred. None of the sources prescribes ECS; they prescribe isolation and serialisability.

### Cited Findings
- (fetched) GGPO requires that "The game simulation must be fully deterministic" and that "The game state must be fully encapsulated and serializable." — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md) (undated, GGPO open-sourced 2019)
- (fetched) GGPO advises to "isolate non-game state from the game state as much as possible", noting a single structure makes save and load straightforward. — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md)
- (fetched) Static variables are named as hidden state to move into saveable form. Pointers in saved state must be rebased on load, so base-plus-offset references are preferred. — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md)
- (fetched) The engine must run a single simulation frame "without rendering the result of that frame", advance by a fixed time quantum, and defer sounds and effects generated during a rollback until it finishes. — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md)
- (fetched) The random generator must be seeded identically and its state kept inside the game state. Wall-clock time must be removed from state or passed as an input. — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md)
- (fetched) GGPO's SyncTest forces a one-frame rollback every frame and compares the original and re-simulated states to find determinism errors. — [GGPO Developer Guide](https://raw.githubusercontent.com/pond3r/ggpo/master/doc/DeveloperGuide.md)
- (fetched, dated 16 Oct 2019) Infil: the game must run "many frames of logic without rendering to the screen, or waiting on the network", and serialisation "must be lightning fast". — [Infil, Netcode p5](https://words.infil.net/w02-netcode-p5.html)
- (fetched, 2019) Zinac's requirements list includes "separate gameplay from presentation layer" and "desync detection". — [Infil, Netcode p5](https://words.infil.net/w02-netcode-p5.html)
- (fetched, 2019) Michael Stallone (NetherRealm), as paraphrased: about two man-years to build serialisation when retrofitting rollback to Mortal Kombat X. Frame cost went from about 10 ms of 16 ms to 32 ms in the naive port. — [Infil, Netcode p5](https://words.infil.net/w02-netcode-p5.html)
- (fetched, 2019) Audio must be tracked across rollbacks (mauve), and destroyed objects are often kept for several frames so a rollback can restore them. — [Infil, Netcode p5](https://words.infil.net/w02-netcode-p5.html)
- (fetched) Photon Quantum states the same shape as a product: it "decouples simulation logic (Quantum ECS) from the view/presentation (Unity)". Systems are "stateless pieces of logic", all state lives in the Frame, and the simulation "allocates no C# heap memory at runtime". — [Quantum intro](https://doc.photonengine.com/quantum/current/quantum-intro)
- (fetched) Klotho (community, Apache-2.0, 92 stars) says rollback is cheap "precisely because state is a pure function of inputs", with a ring buffer of frame snapshots. — [Klotho](https://github.com/xpTURN/Klotho)

### Inferences
- A step function `(state, inputs) -> state` over one blittable state struct satisfies every GGPO requirement by construction. Save and restore become a struct copy, and SyncTest becomes a unit test.
- The NetherRealm retrofit cost is the strongest argument for designing state as plain data from the start, even with no netcode planned.
- For a 1v1 game the whole state is plausibly a few kilobytes, so snapshot cost is negligible. This is my estimate, not a sourced figure.

### Gaps
- No GDC talk was fetched (for example the NetherRealm "8 Frames in 16ms" talk or Riot's rollback write-ups); the Stallone figures are second-hand through Infil.
- No source newer than 2019 on fighting-game architecture principles was read in full.

## 2. Functional core, imperative shell in C# game code

### Takeaway
The pattern is documented for games in general, but I found little Unity-specific material and nothing on `readonly struct` pitfalls. The firm Unity facts concern Burst's data restrictions: no managed objects, so ScriptableObject move data must be copied into unmanaged form.

### Cited Findings
- (snippet) The pattern splits pure logic (core) from a shell that performs side effects, with the shell depending on the core and never the reverse. — [Functional Core, Imperative Shell](https://hummy123.github.io/2024/06/20/Functional-Core,-Imperative-Shell.html)
- (snippet) A Godot C# write-up keeps immutable state and a pure `Update(state, event)` in `core/`, with nodes in `shell/` holding the current state. — [FCIS in Godot](https://dev.to/sammburr/fcis-in-godot-2433)
- (snippet) A match-3 engine write-up lists a small functional core in C#, test-driven development, simulation isolated from presentation, and determinism as goals. — [80.lv](https://80.lv/articles/divide-and-conquer-deterministic-and-scripted-match3-engine/)
- (snippet) Unity's own guidance says regular C# classes have better language facilities than Unity objects for small, composable pieces. — [Unity how-to](https://unity.com/en/how-to/how-architect-code-your-project-scales)
- (snippet) Blob assets "mustn't contain any managed data such as regular arrays, strings, or any other managed object". The usual route is copying ScriptableObject values into a `BlobAssetReference<T>` at bake time. — [Entities blob assets](https://docs.unity3d.com/Packages/com.unity.entities@6.5/manual/blob-assets-concept.html)
- (snippet) The Unity 7000.0 scripting reference lists `BlobObject` and `BlobObjectReference<T>`, which let jobs and Burst code read blob data stored on a Unity object. — [BlobObject](https://docs.unity.com/en-us/engine/7000.0/script-reference/unityengine/blobobject)
- (fetched) Burst function pointers cannot take delegates or most native containers such as `NativeArray`; argument types follow `DllImport` restrictions. — [Burst function pointers, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/csharp-language-support/csharp-function-pointers)

### Inferences
- Frame data (startup, active, recovery, hitbox rectangles) authored in ScriptableObjects needs a one-time conversion to an unmanaged table (blob or `NativeArray` of structs) if the step is Burst-compiled. In plain C# under CoreCLR, the step can read immutable arrays directly.
- Records are reference types and allocate on `with`. For a per-tick state, `struct` passed by `ref` or `in` avoids both garbage and large copies. This is general C# knowledge, not from a fetched source.
- Burst does not support managed types, so `record class`, interfaces and LINQ are confined to the shell if Burst is used.

### Gaps
- No source found on struct-copy costs or `readonly struct`/`in` defensive-copy pitfalls in Unity specifically.
- `BlobObject` semantics in Unity 7 were seen only in a search summary.

## 3. Does Unity Entities help with two to a few dozen entities?

### Takeaway
Evidence is opinion, and it is split. Critics call ECS overkill for few, mostly unique entities; a respected community guide says "Simple ECS" scales down well as an architecture. I found no shipped Unity DOTS fighting game, and Unity's Netcode for Entities is server-authoritative prediction, not GGPO-style rollback.

### Cited Findings
- (fetched, 21 Nov 2024, community author DreamingImLatios) "Simple ECS is best for those who are looking to benefit from the architecture of ECS" and "scales down to fewer entity counts especially well". — [Unity Discussions starter guide](https://discussions.unity.com/t/the-various-ways-to-use-unity-ecs-a-starter-guide/1557214)
- (fetched) The same guide names a trap: using jobs when "main thread code would actually be faster" at low entity counts. It concludes "there is no silver bullet". — [Unity Discussions starter guide](https://discussions.unity.com/t/the-various-ways-to-use-unity-ecs-a-starter-guide/1557214)
- (snippet, opinion) A mobile developer with almost entirely unique entities reported no contiguous-memory or Burst benefit. — [Unity Discussions](https://discussions.unity.com/t/ecs-code-overhead-for-mobile-games/746059) (older thread)
- (snippet, opinion) A blog case study says ECS might be overkill under about 100 active objects. — [InfoSec Write-ups](https://infosecwriteups.com/from-monobehaviour-to-ecs-a-simple-unity-game-case-study-b8adfea65c1e)
- (snippet) Netcode for Entities re-simulates from the snapshot tick to the current tick, and "Only ghosts that received an update in the snapshot are rolled back, not the whole simulation". — [Netcode for Entities prediction](https://docs.unity3d.com/Packages/com.unity.netcode@1.4/manual/intro-to-prediction.html)
- (fetched) The two deterministic rollback frameworks found for Unity both use their own ECS, not Unity Entities: Quantum (sparse-set) and Klotho (custom `ComponentStorage<T>`, Unity 2022.3+ on Mono or IL2CPP). — [Quantum intro](https://doc.photonengine.com/quantum/current/quantum-intro); [Klotho](https://github.com/xpTURN/Klotho)
- (snippet) FightingGameEngine is a Unity fighting prototype with fixed-point physics on Unity 2020.3, with rollback listed as future work. — [FightingGameEngine](https://github.com/JoshHux/FightingGameEngine)
- (fetched, 6 Mar 2026, Unity staff) The Galaxy sample was updated to show "a specific case of cross-platform determinism with Entities". Entities Journaling is deprecated in 6.5. — [CoreCLR, Scripting, and ECS Status Update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- (snippet) By Unity 6.6 all ECS packages are core packages. — [ECS Development Status for Unity 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)

### Inferences
- With two combatants and a handful of projectiles, chunk iteration and job scheduling offer no measurable benefit; the case for Entities would be architectural only.
- Whole-world snapshot and restore is not a first-class Entities operation in any source I found, whereas a single state struct gives it for free. That fits rollback frameworks choosing custom storage.
- Quantum shows that ECS-shaped design (stateless systems over a Frame) works for fighting games, but with a rollback-first data model, not Unity's archetype chunks.

### Gaps
- No measurement of Entities overhead (chunks, structural changes, system scheduling) at tiny entity counts was found.
- No shipped fighting or 1v1 action game on Unity Entities was confirmed.
- The "managed components deprecated" thread and "ECS for all" in Unity 7 appeared in search listings only; unconfirmed.

## 4. Burst without Entities

### Takeaway
Burst works without Entities, through jobs or function pointers, but Unity's own docs warn that a small Burst function called from managed code can be slower than plain C#. No measurement at this scale was found.

### Cited Findings
- (fetched) "Using Burst-compiled function pointers from C# might be slower than their pure C# version counterparts if the function is too small compared to the overhead of P/Invoke interop." — [Burst function pointers, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/csharp-language-support/csharp-function-pointers)
- (fetched) "Where possible, use a job over a function pointer", since jobs give Burst better aliasing information. In Unity's sample a plain job ran 1.93x faster than non-batched function pointers. — [Burst function pointers, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/csharp-language-support/csharp-function-pointers)
- (fetched) Burst remains available under CoreCLR: "you can improve the runtime performance of your project by using the Burst compiler alongside CoreCLR". — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- (fetched) CoreCLR uses a tiered JIT: quick first compilation, then "a tier 2 compilation for any detected hot paths". Unity advises measuring warmed-up runs separately. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- (snippet, hobbyist benchmark on .NET 8) For SIMD workloads: "IL2CPP+Burst > .NET8 == Mono+Burst > IL2CPP > Mono". — [dotnet-burst-comparison](https://www.github.com/tbg10101/dotnet-burst-comparison)
- (snippet, opinion) Marek Fiser predicts CoreCLR with a modern JIT will perform very similarly to Burst. — [Mono vs .NET in Unity](https://hn.jakechampion.name/reader/https://marekfiser.com/blog/mono-vs-dot-net-in-unity)

### Inferences
- A 1v1 step is branchy scalar logic over tiny data (state machines, a few rectangle overlaps). Burst's main gains, vectorisation and aliasing analysis over large arrays, do not apply.
- One Burst call per tick for the whole step keeps interop overhead to a single transition, so it would not hurt. It would matter only if rollback re-simulated many ticks per frame, or if `FloatMode.Deterministic` were wanted (section 5).
- Under CoreCLR the remaining performance case for Burst at this scale is weak; the determinism case is the real one.

### Gaps
- No published microsecond-level figures for a Burst step function over a small state struct.
- No official 2026 Burst-versus-CoreCLR benchmark.

## 5. Determinism: Burst deterministic mode, fixed point, CoreCLR floats

### Takeaway
`FloatMode.Deterministic` is documented in Unity 7000.0 as giving cross-platform consistency on 64-bit targets, for Burst-compiled code only. Managed code under CoreCLR has no equivalent guarantee that I could confirm, so fixed-point or integer state remains the conservative choice.

### Cited Findings
- (fetched) `FloatMode.Deterministic`: "Ensure that floating point calculation in Burst are deterministic, i.e., consistent across all supported platforms. Only supported on 64-bit architectures." — [Burst float precision and determinism, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism)
- (fetched) It uses deterministic math function implementations, disables some optimisations, and flushes subnormals to zero. NaN bit patterns may differ. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism)
- (fetched) Limits: it "only applies to Burst-compiled code"; float inputs computed outside Burst, hardware intrinsics, and function pointers from non-deterministic code can break it. A performance cost is stated without numbers. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism)
- (snippet, 2018) Unity staff then said Burst did not yet support cross-platform determinism; this is superseded by the current docs. — [Unity forum](https://forum.unity.com/threads/burst-compiler-deterministic-floats.522856/)
- (snippet, secondary) .NET's `Math.Sin` documentation is quoted as saying it calls the underlying C runtime, so results can vary by OS or architecture. — [CoreMathSharp](https://www.nuget.org/packages/AndanteSoft.CoreMathSharp)
- (snippet) Float-to-integer conversion of out-of-range values differed between x64 and ARM64 in .NET, with a proposal to standardise on saturation. — [dotnet/runtime #61885](https://www.github.com/dotnet/runtime/issues/61885)
- (snippet) Basic IEEE-754 arithmetic is correctly rounded by mandate; transcendental functions are not. — [Microsoft C++ blog](https://devblogs.microsoft.com/cppblog/bringing-correctly-rounded-math-to-production-with-llvm-libc/)
- (snippet) Fixed-point options for Unity: FixedMathSharp-Unity (`Fixed64`, Q32.32), UnityFixedPointMath (`Fix64`, fork of FixedMath.Net), FixFloat (10-bit fraction, built for Burst and jobs). — [FixedMathSharp](https://www.nuget.org/packages/FixedMathSharp); [UnityFixedPointMath](https://github.com/Yukinyaa/UnityFixedPointMath); [FixFloat](https://github.com/UnityPackage/FixFloat)
- (fetched) Klotho's rule: "no float; all simulation state is FP64 / integer / bool". — [Klotho](https://github.com/xpTURN/Klotho)

### Inferences
- A 2D fighter with frame data can keep all simulation state in integers (sub-pixel positions, frame counters), avoiding both a fixed-point library and float questions. This is common practice in the genre; I have no fetched source for it.
- For a local-only game, same-machine determinism is enough for replays and tests, and plain floats usually suffice; cross-machine determinism matters only for netplay or shared replays.

### Gaps
- No authoritative .NET statement on whether RyuJIT contracts multiply-add into FMA or guarantees identical results across x64 and ARM64.
- Which math functions Burst's deterministic mode covers is not listed in the docs.
- Photon Quantum's FP type details were not fetched.

## 6. Reconciling SOLID, DRY and KISS with data-oriented design

### Takeaway
The sources resolve the tension by context, not by rule: keep data plain and contiguous, keep logic simple, and stop before a framework unless scale demands one. All of this is opinion.

### Cited Findings
- (fetched, 15 Aug 2024) Karl Zylinski: store entities contiguously as `Array<Entity>`, avoid inheritance in favour of unions or enums for variants, and use index-plus-generation handles. — [Engineered.at](https://engineered.at/articles/data-oriented-ideas-for-small-gamedev-teams)
- (snippet, opinion) Sebastiano Mandalà says SOLID "at glance" looks incompatible with ECS and examines how they fit. — [Sebaslab](https://www.sebaslab.com/?p=2096)
- (snippet, opinion) Over-applying SOLID in small applications adds needless complexity. — [Baeldung](https://www.baeldung.com/cs/solid-principles-avoid)
- (snippet, opinion, 2018) "OOP is dead, long live OOP" argues ECS advocacy often overstates OOP's flaws. — [GameDev.net](https://www.gamedev.net/blogs/entry/2265481-oop-is-dead-long-live-oop/)
- (snippet) Unity's roundtable advises beginners to write as straightforward and simple code as possible. — [Unity blog](https://unity.com/blog/engine-platform/dots-webinar-roundtable-q-a)
- (snippet) An ECS critique collection notes many games never reach the entity count where ECS makes a difference. — [ECS critiques](https://caioraphael1.github.io/studies/Design%20Patterns/Data%20Oriented%20Design%20-%20ECS/Data%20Oriented%20Design%20-%20ECS-critiques.html)

### Inferences
- In a pure-function design, single responsibility maps to one function per rule (input buffering, state transition, hit resolution, round logic). Open-closed maps to data-driven move tables, and dependency inversion to the shell depending on the core.
- DRY is served by one move-definition format consumed by both simulation and tools. KISS argues against adopting Entities for two combatants.

### Gaps
- The Zylinski page as fetched did not contain the "stop at good enough before full ECS" advice that the search summary attributed to it; treat that attribution as unconfirmed.
- No rigorous source directly reconciles SOLID with data-oriented design.

## 7. Lighter alternatives to Unity Entities

### Takeaway
Small C# ECS libraries exist and run in Unity, but the benchmarks are self-reported and none was confirmed on Unity 7 or CoreCLR. For two combatants, plain structs and fixed arrays are the lightest option and match what rollback frameworks do internally.

### Cited Findings
- (snippet, self-reported by Friflo) Benchmark ratios: Friflo 1.00, Leopotam 2.57, Arch 6.96, fennecs 19.02, Morpeh 21.09 (lower is better). — [Friflo.Engine.ECS](https://www-1.nuget.org/packages/Friflo.Engine.ECS)
- (snippet) Friflo lists support for .NET Standard 2.1, .NET 5 to 10, Unity, Godot and Native AOT. — [Friflo.Engine.ECS](https://www-1.nuget.org/packages/Friflo.Engine.ECS)
- (snippet) A third-party benchmark collection warns in its own header: "Don't search truth here. There won't be any." — [other-ecs-benchmarks](https://github.com/blackbone/other-ecs-benchmarks)
- (snippet) Arch's README claims it is on average faster than other C# ECS and lists Unity integration guides. — [Arch](https://github.com/bliuk/arch) (this URL looks like a fork; the canonical repository was not verified)
- (snippet) ME.BECS is a Unity ECS with a fixed-point port of Unity Physics. — [ME.BECS](https://www.github.com/chromealex/ecs)
- (fetched) Klotho ships a custom ECS with FP64 and frame snapshots, targeting Unity 2022.3+ and Godot 4.4+ on net8.0. — [Klotho](https://github.com/xpTURN/Klotho)

### Inferences
- These benchmarks measure iteration over thousands to millions of entities and say nothing useful at two to a few dozen.
- Libraries targeting .NET Standard 2.1 or modern .NET should load under CoreCLR, but Burst compatibility differs per library and is unverified.

### Gaps
- No confirmation that Arch, Friflo, Morpeh or LeoECS has been tested on Unity 7 or the CoreCLR back end.
- Morpeh's and LeoECS's current maintenance status was not checked.

## Cross-cutting note on Unity version status
- (fetched, 6 Mar 2026) Unity's plan: experimental CoreCLR player in 6.7 LTS (the last Mono-based release), and .NET 10, C# 14 and a CoreCLR editor in 6.8. — [Status update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- (fetched) A 7000.0 manual exists on docs.unity.com and documents CoreCLR and Burst side by side; it does not say whether CoreCLR is default or experimental there. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- Gap: Unity 7's release status and which ECS changes it carries were not confirmed from a primary announcement.
