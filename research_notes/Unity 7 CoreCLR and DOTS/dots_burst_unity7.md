# DOTS (Entities, Burst, Jobs, Collections, Mathematics) in Unity 7 (7000.0) on CoreCLR

Scope notes for the report writer:
- No file was written; these are the full notes.
- Page contents were read through a summarising fetch tool, so quotations are as that tool relayed them and should be checked against the page before being printed verbatim.
- I stopped at about 19 tool calls. Several key questions have no primary-source answer; they are listed under Gaps rather than filled in.
- Unity staff posts from March 2026 speak of "Unity 6.8"; from June/July 2026 the same deliverables (CoreCLR Editor, .NET 10, C# 14, Mono removed) are attributed to "Unity 7.0". That 6.8 became 7.0 is my inference; no source states the rename.

## 1. Entities in Unity 7: core or package, "ECS for all", EntityId, changes from 1.x

### Takeaway
Entities is a core package versioned with the Editor (since 6.4; "7.0" in the 7000.0 docs), but it is still a distinct ECS alongside GameObjects. GameObject and entity unification is only partly shipped (EntityId, unified Hierarchy), and the piece that would remove subscenes is explicitly not in 7.0.

### Cited Findings
**Release status**
- Unity 7 was announced at Unite Seoul 2026 (recap dated 21 July 2026): Preview in December 2026, full release targeted for Q1 2027, described as a continuation of Unity 6 with "no breaking changes". — [Unity blog](https://unity.com/blog/unite-seoul-keynote-2026-recap)
- Unity 7.0 alpha was announced on 5 October 2026 (build 7000.0.0a7), with two alpha builds per week; no beta or release date was given in that post. — [Unity Discussions](https://discussions.unity.com/t/unity-7-0-alpha-is-now-available/1738310)
- The 7000.0 manual is labelled "Unity 7.0 Beta" in the docs version selector. — [Unity Manual 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism)
- Unity 7.0 is planned to strip Mono completely and ship a CoreCLR Editor and CoreCLR Desktop Player with .NET 10 and C# 14; 6.7 LTS is the last Mono release. — [Unity Discussions, June 2026](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- During the alpha, Editor and Player compatibility levels were still .NET Standard; full .NET compatibility was "probably not in the alpha period". Domain reloads are replaced by code reloads using Assembly Load Contexts. — [Unity Discussions](https://discussions.unity.com/t/unity-7-0-alpha-is-now-available/1738310)

**Packaging**
- Entities, Collections, Mathematics and Entities Graphics became core packages in Unity 6.4, shipping with the Editor and versioned with it. The 1.x packages keep receiving bug fixes for their minimum Unity versions. — [ECS status, December 2025](https://discussions.unity.com/t/ecs-development-status-december-2025/1699284/1)
- By 6.6, "all of the ECS packages are now core packages". — [ECS status for 6.6, 29 June 2026](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)
- The 7000.0 manual lists `com.unity.entities` as a core package (manual version 7.0), "fixed to a single version matching the Editor version". Entities Graphics, Unity Physics and Character Controller are in the same core list. — [Unity Manual 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/packages-list/packages-all/pack-core/com-unity-entities)

**"ECS for all" and unification**
- The plan changed to incremental delivery across Unity 6 releases. Staff: "Every GameObject will have the ability to have ECS component data attached to it." — [ECS status, December 2025](https://discussions.unity.com/t/ecs-development-status-december-2025/1699284/1)
- Staff on the 7.0 alpha thread: "There is no one single release where you should expect to see 'ECS For All' on a feature list." "Hierarchy without Subscenes (a component of Unified Authoring)" will not be in 7.0. — [Unity Discussions](https://discussions.unity.com/t/unity-7-0-alpha-is-now-available/1738310)
- EntityId: introduced in 6.4 with InstanceID marked obsolete; obsolete members became compile errors in 6.5. — [Migration guide](https://docs.unity.com/en-us/engine/7000.0/manual/scripting/instanceid-to-entityid-migration)
- EntityId became 8 bytes, matching the Entity type; the migration was complete in 6.6. It is intended to identify both UnityEngine.Objects and entities and to share the Entity allocator. Staff describe this as groundwork for making Entities APIs available to GameObjects, not as that feature shipped. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852); [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)
- The new Hierarchy window shows worlds, entities and subscenes together; it is the default in 6.6, and the Entities Hierarchy window is deprecated. — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)

**Changes from Entities 1.x (shipped in 6.5 and 6.6)**
- Managed components are deprecated in favour of `UnityObjectRef<T>`: class-based `IComponentData`, managed `ISharedComponentData`, and `AddComponentObject`/`GetComponentObject`/`SetComponentObject`. Existing code still works; removal is "in a future version". — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)
- Companion components "will be accessible from an unmanaged API before the full release" (staff, no version given). — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)
- Other 6.6 changes: ECB operations return usable entities, ECB multi-playback is deprecated, Entity Store V1 is removed, and `com.unity.entities` no longer depends on `com.unity.serialization` (itself deprecated). — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480); [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- Entities Journaling was deprecated in 6.5. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- Subscenes and baking remain: 6.6 added `EntitySceneImporterDeterminismChecker.Check()`, which compares two fresh subscene imports. — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)
- Staff (Ted_Wikman): the API surface has been "fairly stable" since Entities 1.0, but there will never be "API completion". — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)

### Inferences
- In 7.0 the authoring model is still Entities 1.x in shape: subscenes plus bakers, since the unified-authoring piece is deferred.
- New code should avoid managed components and use unmanaged components with `UnityObjectRef<T>` for references to Unity objects.

### Gaps
- No source read confirmed changes (or their absence) to `SystemAPI`, `ISystem`, `IJobEntity` or the source generators in 7.0. They were not mentioned in any 2026 status post I read.
- Whether a 7000.0.0b build is publicly downloadable was not confirmed; only the docs label says "Beta" and the keynote says "Preview in December".
- No ECS status post specific to 7.0 was found.

## 2. Burst under CoreCLR

### Takeaway
Burst is still shipped and documented for 7000.0, now as a built-in engine module (since 6.6), and described as supplemental to CoreCLR or IL2CPP. I found no Unity statement or benchmark comparing Burst with the CoreCLR JIT inside Unity; Unity says major CoreCLR performance work is deferred to the LTS after 7.0.

### Cited Findings
- 7000.0 manual: Burst compiles the HPC# subset through LLVM. It "can't replace CoreCLR or IL2CPP" and is supplemental to either; JIT in Editor Play mode, AOT in Player builds. Managed objects are not supported; use Unity.Collections and Unity Mathematics instead. — [Introduction to Burst, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/introduction-to-burst)
- Since 6.6, Burst's functionality "is now entirely built-in". `manifest.json` references redirect automatically; embedded or locally modified Burst copies break on upgrade. — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- Unity is "explicitly delaying major performance optimization work" until the LTS after 7.0, in 2027; the first phase targets functionality and performance parity. — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- Unite 2024, as relayed by a search summary only: Burst should feel like "an under-the-hood optimization", and with CoreCLR "maybe we won't need Burst everywhere". Older material, and I did not read the page myself. — [Unite 2024 CoreCLR thread](https://discussions.unity.com/t/coreclr-and-net-modernization-unite-2024/1519272?page=17)
- Independent micro-benchmark (Aras Pranckevičius, 11 June 2026; 10M square-root sum, Ryzen 5950X):

  | Variant | Time |
  |---|---|
  | Burst + Unity.Mathematics | 34–35 ms |
  | C++ /O2 | 35 ms |
  | Standalone .NET 10, `MathF` | 37 ms |
  | IL2CPP player, `Mathf` / `MathF` | 35 ms |
  | IL2CPP player, Mathematics | 59 ms |
  | Mono player | 142–212 ms |
  | Burst + `Mathf` | 60–67 ms |

  The .NET 10 figure is outside Unity. `System.MathF` does not compile under Burst. — [aras-p.info](https://aras-p.info/blog/2026/06/11/Unity-vs-floating-point/)
- Marek Fiser's blog predicts that CoreCLR's JIT will perform similarly to Burst for scalar code; this is a prediction, not a measurement. — [marekfiser.com](https://marekfiser.com/blog/mono-vs-dot-net-in-unity/)
- Older suites: [nxrighthere/BurstBenchmarks](https://github.com/unitycoder/BurstBenchmarks) compares Burst, IL2CPP, Mono and RyuJIT on .NET Core 3.1 (outdated); [dotnet-burst-comparison](https://www.Github.com/tbg10101/dotnet-burst-comparison) compares Burst with plain .NET (date and versions not checked).
- FloatMode in the 7000.0 manual:
  - Options are Strict (default), Fast and Deterministic.
  - Deterministic gives consistent results across supported platforms, 64-bit architectures only, using deterministic math implementations and flushing denormals to zero.
  - Caveats: NaN bit patterns may differ; hardware intrinsics break it; it covers only Burst-compiled code; non-deterministic inputs or function pointers from non-deterministic code break it; performance may drop.
  - The page does not mark it experimental. — [Float precision and determinism, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism)
- The Galaxy sample gained a cross-platform determinism demonstration. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)

### Inferences
- On the one scalar micro-benchmark available, .NET 10 RyuJIT is within about 6% of Burst. Burst's remaining advantages would be auto-vectorisation, AOT targets (IL2CPP platforms), FloatMode.Deterministic and the no-GC guarantee, but no 2026 source quantifies them under Unity's CoreCLR.
- Cross-platform floating-point determinism remains a Burst-only feature; CoreCLR-compiled code is outside its guarantee.

### Gaps
- No Unity statement found that says whether Burst is recommended over plain C# on CoreCLR, and no benchmark of Burst against CoreCLR inside Unity 6.7 or 7.0.
- Function pointers, SharedStatic and direct calls to Burst-compiled static methods were not on the 7000.0 pages read (they likely sit under "Burst C# language support", which I did not fetch). Their status in 7.0 is unconfirmed, though the intro page confirms static methods can be Burst-compiled.
- A "March Burst post" linked from the June 2026 update was not read.

## 3. Job system and native containers under a moving GC

### Takeaway
No official statement of job-system or NativeContainer API changes for CoreCLR was found. Native containers use unmanaged memory, so a moving GC does not affect them; the risk is confined to code that holds raw pointers to managed arrays.

### Cited Findings
- `UnsafeUtility.PinGCArrayAndGetDataAddress` pins a managed array so the GC cannot relocate it; release with `ReleaseGCObject`. — [Unity Scripting API](https://docs.unity3d.com/ScriptReference/Unity.Collections.LowLevel.Unsafe.UnsafeUtility.PinGCArrayAndGetDataAddress.html)
- Unity's CoreCLR porting blog describes engine-side work to make native references to managed objects GC-safe (GCHandle-backed `ScriptingObjectPtr`); it does not discuss the job system. — [Unity blog](https://blog.unity.com/engine-platform/porting-unity-to-coreclr)
- In the Unite 2024 thread, users raised stale pointers from spans over managed arrays converted to NativeArray; the replies advising `fixed` or a pinned GCHandle are community answers, not Unity commitments (search summary only). — [Unity Discussions](https://discussions.unity.com/t/coreclr-and-net-modernization-unite-2024/1519272?page=17)
- 6.6 introduced multi-threaded allocation via mimalloc; no figures published. — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- Managed components in Entities are being deprecated (see section 1). — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)

### Inferences
- Code that uses only `NativeArray` and other Allocator-backed containers with blittable structs needs no change. The managed-component deprecation fits a direction of removing managed references from ECS data, though no source links it to the GC.

### Gaps
- Which GC mode Unity's CoreCLR uses (compacting, concurrent, server or workstation) and whether jobs may touch managed objects under it: not found.

## 4. 2D with Entities

### Takeaway
There is no first-party ECS path for sprites; 2D with Entities means either hybrid GameObjects or the GameObject-free low-level APIs (`Graphics.RenderSprite`, Physics Core 2D) driven from systems or jobs.

### Cited Findings
- `Graphics.RenderSprite` submits a sprite for rendering without a GameObject; in the 7.0 docs it is affected by 2D lights and sprite masks but does not support shadows. — [Scripting API 7000.0](https://docs.unity.com/en-us/engine/7000.0/script-reference/unityengine/graphics/rendersprite)
- Unite Seoul: RenderSprite APIs render "thousands of sprites without GameObject overhead" and work with 2D lights, Sprite Masks and the SRP Batcher. — [Unity blog](https://unity.com/blog/unite-seoul-keynote-2026-recap)
- Physics Core 2D (`Unity.U2D.Physics`, formerly LowLevelPhysics2D) is built on Box2D v3, multi-threaded, available since the 6.3 beta, and a built-in module from 6.5. Queries work in C# jobs. The legacy single-threaded 2D physics remains alongside it. — [Manual 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/unity2d/2d-physics-api/introduction); [6.5 thread](https://discussions.unity.com/t/physics-core-2d-in-unity-6-5/1715178); [6.3 thread](https://discussions.unity.com/t/low-level-2d-physics-in-unity-6-3/1683247)
- Staff on determinism: "as deterministic as Box2D is", not widely tested and not guaranteed. Box2D is C, so Burst's float mode does not apply to it. — [6.3 thread](https://discussions.unity.com/t/low-level-2d-physics-in-unity-6-3/1683247)
- A Burst compile error on `PhysicsTransform.identity` in a job was fixed in 6000.3.8f1, which shows the API is meant to be used from Burst jobs. — [Unity Discussions](https://discussions.unity.com/t/using-physicstransform-identity-in-a-job-results-in-burst-compilation-errors/1709371)
- Community posts (not staff): Entities Graphics does not support SpriteRenderer or sort order, and it is "not on the roadmap". — [thread 1](https://discussions.unity.com/t/entities-renderer-and-sprite-rendering/902415); [thread 2, Entities 1.4.2](https://discussions.unity.com/t/how-do-i-control-the-entities-2d-rendering-order/1691530)
- The old 2D Entities package (0.22 to 0.31) was tied to Project Tiny and is obsolete. — [Package docs](https://docs.unity3d.com/Packages/com.unity.2d.entities@0.31/manual/index.html)
- Third-party NSprites renders entity sprites with instanced procedural draws; its README lists Unity 2020/2021 and Entities 0.51, so it may be outdated. — [GitHub](https://github.com/Antoshidza/NSprites)
- The 7000.0 core package list includes Input System, uGUI and 2D Sprite as ordinary GameObject-side packages. — [Unity Manual 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/packages-list/packages-all/pack-core/com-unity-entities)

### Inferences
- Sprite rendering has no baked ECS path: use hybrid SpriteRenderers or call `RenderSprite` from a system.
- 2D physics has no ECS components; the Physics Core 2D handle-based API can be called from systems and jobs. Unity Physics (ECS) is 3D.
- No ECS-native path was found for 2D animation, Input System, UI Toolkit or uGUI. They presumably remain on the managed side and feed data into ECS; this is my inference, not a sourced fact.

### Gaps
- No Unity statement on 2D animation, UI Toolkit, Input System or Addressables with Entities in 7.0 was found. Addressables was not researched; Entities content has historically been loaded through subscenes and content archives, which I did not verify for 7.0.
- Whether `RenderSprite` is callable from Burst jobs or is main-thread only: not confirmed.

## 5. Costs of Entities for a small project

### Takeaway
Unity publishes no explicit entity-count threshold that I could find; community guidance is consistent that low entity counts do not justify Entities, and Unity's own 2026 posts show an API still in deprecation churn.

### Cited Findings
- Community guide: small scope with low entity counts is a case where DOTS is probably the wrong tool; a hybrid approach (GameObjects for scene and UI, DOTS for hot loops) often wins. — [gamineai.com](https://gamineai.com/blog/data-oriented-design-unity-when-and-why-use-dots)
- Burst-compiled jobs are harder to debug than non-Burst jobs. — [The Unity DOTS Guide](https://ulrikdamm.github.io/unity-dots-guide)
- A community user reported Burst compile times of 30 seconds or more and asked staff about improvements; no answer on the page. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- Stability signals in 2026: managed components deprecated, Journaling deprecated, `com.unity.serialization` deprecated, Megacity and ECS Racing samples archived (focus samples are HelloCube, GalaxySample and Character Controller), breaking changes announced through "Planned breaking changes" posts. — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480); [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- Tooling improvements: Systems window scheduling column, Memory Profiler labels for Entities and Collections allocations, debug-only component lifecycle callbacks. — [ECS status for 6.6](https://discussions.unity.com/t/ecs-development-status-for-unity-6-6/1724480)

### Inferences
- A small project adopting Entities in 7.0 takes on subscene and baking authoring, hybrid bridges for 2D rendering, UI and input, and an API surface with pending removals, while the unification that would reduce this cost is deferred past 7.0.

### Gaps
- No Unity-authored advice for small entity counts was found, and no measured compile-time or iteration-time data for Entities on CoreCLR.
- Testing workflow for Entities in 7.0 was not researched.

## 6. Burst and Jobs without Entities

### Takeaway
This is supported and documented in the 7000.0 manual: Burst is described as usable independently of ECS, on jobs and on static methods.

### Cited Findings
- 7000.0 manual: Burst was designed for the job system (structs implementing `IJob`), can also compile static methods within the HPC# subset, and "can be used independently in any project". Code is compiled when it is Burst-compatible, Burst is enabled, and it is marked `[BurstCompile]` or referenced from such code. — [Introduction to Burst, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/burst/introduction-to-burst)
- Community guide: Jobs, Burst and Entities are "only loosely coupled", and you can use whichever fits. — [The Unity DOTS Guide](https://ulrikdamm.github.io/unity-dots-guide)
- Physics Core 2D and `RenderSprite` are GameObject-free APIs outside Entities (see section 4). — [Unity blog](https://unity.com/blog/unite-seoul-keynote-2026-recap)

### Inferences
- A pure-data core (blittable structs in NativeArrays, static Burst methods or `IJob`), with thin MonoBehaviour or RenderSprite presentation, gets Burst and FloatMode.Deterministic without subscenes or baking.

### Gaps
- Function-pointer and direct-call details for 7.0 are unconfirmed (see section 2).
