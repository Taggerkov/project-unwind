# Unity 7 (7000.0) on CoreCLR: research notes, state as of 17 December 2026

All findings come from web fetches whose pages were summarised by a fetch tool, so "quoted" sentences are second-hand and worth re-checking before verbatim use. I could not find an announcement that the 7.0 beta has shipped; the 7000.0 manual pages were reported as labelled "Unity 7.0 Beta", but release pages found were alphas only. No files were written.

## 1. .NET and C# versions, BCL profile, netstandard libraries

### Takeaway
Unity 7 targets .NET 10 and C# 14 on desktop, mobile and Web targets through a fixed ".NET" API compatibility level. .NET Standard 2.1 with C# 9 remains only for platforms not on that level.

### Cited Findings
- The 7000.0 manual lists three API compatibility levels: **.NET** ("currently .NET 10, and Unity compiles your code with C# 14"), **.NET Standard 2.1** (C# 9) and **.NET Framework** (4.8 plus netstandard2.1 APIs, C# 9). — [.NET profile support, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- The .NET level is fixed, not selectable, on Windows, macOS, Linux (including Dedicated Server), Android, iOS, tvOS, visionOS, Web and QNX. Embedded Linux and UWP still use the selectable .NET Standard 2.1 or .NET Framework level with C# 9. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- Editor scripts use the .NET level when the active build target uses it. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- On .NET-level platforms Unity defines `NET` and the `NET10_0` symbol family, and does not define `NET_STANDARD`, `NETSTANDARD` or `NET_4_6`. The manual recommends `#if NET10_0_OR_GREATER`. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- BCL: .NET-level platforms use the .NET 10 BCL with both CoreCLR and IL2CPP; elsewhere IL2CPP keeps the older Mono-derived class libraries. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- The managed plug-in table says: netstandard plug-ins supported, .NET Framework plug-ins limited, ".NET Core (any version)" not supported. The table's columns cover only the .NET Standard 2.1 and .NET Framework levels, not the new .NET level. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- Types that .NET 10 lacks (for example `SqlConnection`, `SerialPort`) fail to compile on .NET-level platforms. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- Upgrade guide: only one target framework is exposed; precompiled assemblies targeting other TFMs "may break"; APIs moved out of the BCL (for example `Microsoft.Win32.Registry`) are restored by adding the NuGet package. — [Path to CoreCLR, 2026: Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Staff (joncham, 27 March 2026): the target is the .NET 10 API surface, some APIs may not work on some platforms, `System.Reflection.Emit` is unsupported on IL2CPP, `System.Numerics.Vector3` is usable but not used by Unity components. — [same thread](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Timeline: the first 7.0 alpha (5 October 2026) "still targets C# 9 and .NET Standard 2.1"; .NET 10 and C# 14 arrived in the CoreCLR Editor in 7.0 alpha 22. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- .NET 10 causes ambiguous-reference errors (CS0104) for `SkipLocalsInitAttribute` and `RequiredMemberAttribute`; `Unity.Burst.CompilerServices.SkipLocalsInitAttribute` is deprecated. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- The bundled runtime is a .NET 10 `release/10.0` servicing build (stated in 6000.7.0a4 notes). — [6000.7.0a4 release notes](https://unity.com/releases/editor/alpha/6000.7.0a4)

### Inferences
- netstandard2.0 and 2.1 NuGet libraries should load on the .NET level, as net10.0 consumes netstandard assemblies; the manual's table does not state this for the .NET level.
- Code shared between Unity 6 and 7 needs `#if NET10_0_OR_GREATER` branches, not `NET_STANDARD` checks.

### Gaps
- Whether the "Latest" section of the upgrade guide still reads C# 9 / netstandard2.1 is unclear; the summary reported both that and C# 14 from 7000.0.0a22.
- No explicit statement on net8.0 or net9.0 targeted DLLs.

## 2. Editor and players: CoreCLR, Mono, IL2CPP, NativeAOT

### Takeaway
The Unity 7 Editor embeds CoreCLR with no Mono, and desktop players get a non-experimental CoreCLR backend. IL2CPP stays for the other platforms and is being moved to the .NET 10 BCL one platform at a time.

### Cited Findings
- "The Unity Editor embeds CoreCLR, so your C# code is managed by it and subject to its constraints when running in the Editor's Play mode." CoreCLR uses tiered JIT. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- The 7.0 alpha is "the first CoreCLR-powered Editor without Mono". — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- "Unity 6.7 LTS serves as our final release built upon Mono"; in 7.0 "Mono is completely stripped from the ecosystem". — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- In 6.7 the CoreCLR desktop player and an IL2CPP iOS player are experimental, unsupported, and restricted to C# 9 and netstandard2.1. — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299); [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- IL2CPP: "all platforms are being migrated to an updated IL2CPP", bringing a .NET 10 based BCL plus fixes; C# 14 and .NET 10 support follows that migration per platform. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- IL2CPP is AOT and "doesn't support dynamic code generation"; CoreCLR's JIT does. — [.NET profile support, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- Secondary source: Unity has no plans to retire IL2CPP; consoles, iOS and other restricted platforms keep relying on it. — [Ocean View Games, reviewed 24 October 2026](https://oceanviewgames.co.uk/blog/posts/unity-path-to-coreclr)
- Naming: the Mono-free release was called 6.8 in the March 2026 plan and became Unity 7.0. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852); [Ocean View Games](https://oceanviewgames.co.uk/blog/posts/unity-path-to-coreclr)
- Schedule announced at Unite Seoul (July 2026): a Unity 7 preview in December 2026 and full release in Q1 2027. — [Unite Seoul recap](https://unity.com/blog/unite-seoul-keynote-2026-recap)
- 7000.0.0a8: CoreCLR player builds no longer include runtime files that are never loaded. 7000.0.0a11: `Environment.Exit()` throws `PlatformNotSupportedException` on CoreCLR; use `Application.Quit()`. — [a8 notes](https://unity.com/releases/editor/alpha/7000.0.0a8); [a11 notes](https://unity.com/releases/editor/alpha/7000.0.0a11)

### Gaps
- NativeAOT: no Unity statement found in any source read.
- Whether a Mono player backend can still be selected in 7.0: "completely stripped" implies no, but I did not see the backend list.
- Console platforms are not named in the .NET-level list; their status is unconfirmed.
- Beta shipment not confirmed; press and Unity disagree on "preview" versus "beta" for December. — [search results including TechTimes](https://www.techtimes.com/articles/321162/20260721/unity-7-promises-zero-rebuild-engine-beats-unreal-market-year.htm)

## 3. Code reload without AppDomains

### Takeaway
Domain reload is gone; the Editor loads code into several AssemblyLoadContexts and unloads only the user context on a script change. Unloading is cooperative, so user code must release statics, strong GCHandles, threads and event subscriptions or it leaks the old context.

### Cited Findings
- Five phases: recompile, serialise managed objects, unload assemblies, reload, deserialise and initialise. — [ALC leak intro, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-intro)
- Three context groups: Base (.NET BCL and core scripting, whole session), Unity (Editor and engine assemblies, usually survive reloads), User (scripts and package code, reloaded on change). — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-intro)
- A context unloads only if no thread runs one of its methods and no outside code references its assemblies, types or objects ("a static field or a strong GCHandle"). — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-intro)
- A leak keeps the old context alive: memory grows per reload, GC scans more, and leaked handlers or threads run work twice. The Editor reports leaks a few seconds after the reload and writes `Logs/ALCLeaks.json`. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-intro)
- Three documented causes and fixes, each in a static method marked `[OnCodeUnloading]`:
  - **GCHandles**: strong or pinning handles block unloading, `GCHandleType.Weak` does not; free them.
  - **Threads and Tasks**: cancel through a `CancellationToken` and wait for completion.
  - **Long-lived references**: unsubscribe events and remove entries from static collections on BCL or Unity types.
  — [ALC leak fixes, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-fixes)
- Diagnostics: `-record-managed-allocation-callstacks 1` (GCHandle stacks) or `2` (all managed allocations). — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-reload-leaks/alc-leak-fixes)
- Lifecycle attributes in `Unity.Scripting.LifecycleManagement`, in symmetric pairs: `[OnAssemblyLoaded]`/`[OnAssemblyUnloading]`, `[OnCodeLoaded]`/`[OnCodeUnloading]`, `[OnCodeInitializing]`/`[OnCodeDeinitializing]`. `[OnEnteringPlayMode]`/`[OnExitingPlayMode]` are in `UnityEngine`; `[OnEnteringEditMode]`/`[OnExitingEditMode]` are Editor only. — [Code lifecycle, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-lifecycle-section/lifecycle)
- `[OnCodeInitializing]` is the replacement for `[InitializeOnLoad]`, `[InitializeOnLoadMethod]` and `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`, and runs before them. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-lifecycle-section/lifecycle)
- In a player there is no code reload: each scope is entered once at start and exited once on quit. `[OnEnteringPlayMode]` runs at player start. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-lifecycle-section/lifecycle)
- Exceptions in callbacks are logged and do not cancel the transition; a throwing static constructor stops lifecycle registration for the rest of that assembly. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/code-reload-serialization/code-reload/code-lifecycle-section/lifecycle)
- Entering Play mode: the default is code reload off, so "your code must handle the reset of static state in other ways". — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- Upgrade guide: statics persist; `AppDomain.DomainUnload` no longer fires; `AppDomain.CurrentDomain.GetAssemblies()` warns (use `UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()`); `Assembly.Location` returns an empty string; some `Assembly.Load` overloads are compile errors (use `CurrentAssemblies.LoadFromPath` / `LoadFromBytes`). — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Upgrade guide: containers that do not clear removed slots, and `MemoryPool<T>` buffers, can keep objects alive and block unloading. — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Staff (HaraldNielsen, 30 March 2026): automatic static cleanup clears readonly list and dictionary fields and resets other statics to their initial value. — [Upgrade Guide thread](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Iteration speed is not yet improved: follow-up work includes "migration of modules to a longer living ALC" and "completing our managed object serialization". Edit-and-continue is not set up. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- Announced, not shipped: reloading "only what's necessary" and the Seoul live-iteration demo, which is "still in the long term plans". — [Unite Seoul recap](https://unity.com/blog/unite-seoul-keynote-2026-recap); [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)

### Inferences
- Attribute names conflict between sources: the March 2026 upgrade guide names `[AutoStaticsCleanup]`, `[BeforeCodeUnloading]` and `[AfterCodeReloadSerialization]`, while the 7000.0 manual uses the `[OnCode...]` names. The manual is newer, so treat its names as current, and check whether `[AutoStaticsCleanup]` still exists.
- A native plugin holding a managed callback pointer or strong handle is the same leak class as cause 1 and must be released in `[OnCodeUnloading]`.

### Gaps
- No documentation read covers timers, `[ThreadStatic]`, serializer caches or native callbacks as leak causes.
- The exact relation of `[RuntimeInitializeOnLoadMethod]` load types other than `SubsystemRegistration` to the new scopes was not read (an execution-order reference page exists).

## 4. Garbage collector, pinning, object lifetime, interop, language features

### Takeaway
The Editor and CoreCLR players use the CoreCLR GC (precise, moving, generational) and RyuJIT, while IL2CPP keeps Boehm "for the foreseeable future". Official 7000.0 guidance found on pinning is the generic GCHandle rule; I found nothing current on fake null, Awaitable, LibraryImport or UnmanagedCallersOnly.

### Cited Findings
- Editor and CoreCLR standalone players use the CoreCLR GC and RyuJIT; "IL2CPP will continue to use the existing Boehm GC for the foreseeable future." — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- Boehm is conservative and non-moving; the CoreCLR GC is precise and moving, so native code cannot hold raw pointers into managed memory. Unity's engine uses managed stack references or GCHandles, and GCHandles carry overhead. Possibly outdated (2023). — [Porting Unity to CoreCLR](https://unity.com/blog/engine-platform/porting-unity-to-coreclr)
- Pinning: the runtime keeps marshalled data in place for the duration of a normal native call; pin with `GCHandle.Alloc(obj, GCHandleType.Pinned)` only when native code keeps the pointer after the call returns. — [Pass data, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/plug-ins/native/pass-data/introduction)
- Large-object threshold is 85 kilobytes (joncham, 27 March 2026). — [Upgrade Guide thread](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- 7000.0.0a11: managed GC is no longer forced after a scene load in the CoreCLR Editor. — [a11 notes](https://unity.com/releases/editor/alpha/7000.0.0a11)
- EntityId: from Unity 6.5, InstanceID methods and fields produce obsolete errors; EntityId is 8 bytes and is meant to identify both UnityEngine.Objects and Entities. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- Interop changes in the upgrade guide:
  - Mono helper libraries (`MonoPosixHelper.dll`) are not shipped; calls throw `DllNotFoundException`.
  - `IntPtr.ToInt32()` throws `OverflowException` on 64-bit.
  - Managed exceptions thrown through Burst or other native frames do not propagate and can terminate the process.
  - Burst `FunctionPointer<T>.Invoke` gives compile error UAC2016 unless `T` and its signature types are public or internal.
  — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Behaviour differences from Mono in the same guide:
  - Static constructors run on first field access, possibly on background threads.
  - Access checks are stricter (`MethodAccessException`).
  - Floating-point is IEEE 754, so results may differ from Mono; IL2CPP and Burst are unaffected.
  - `String.GetHashCode` is not stable across processes.
  - Fewer text encodings are registered by default.
  - Culture names must follow RFC 4646.
  - Explicit interface implementations on a base class dispatch differently unless the derived class re-lists the interface.
  — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- C# 14: array extension calls such as `Contains` bind to span overloads, which breaks interpreted expression trees; call `AsEnumerable()` first. — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Debugging uses "the normal .NET debugger", with mixed-mode debugging on Windows. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)

### Inferences
- `Span<T>`, ref structs, function pointers, `LibraryImport` and `UnmanagedCallersOnly` are part of .NET 10 and C# 14, so they should be available on .NET-level platforms; no Unity page read confirms how each behaves on IL2CPP.
- Code that must run on both CoreCLR and IL2CPP faces two GCs (moving and non-moving), so pinning must be correct for the moving one.

### Gaps
- "Fake null" and UnityEngine.Object lifetime under CoreCLR: no source found.
- async/await, `Awaitable` and the synchronisation context: no source found.
- Sibling manual pages on DllImport, strings and structs exist but were not read.

## 5. MSBuild, SDK-style projects, global.json, NuGet.config, .slnx, analyzers

### Takeaway
In 7000.0 the manual says "By default Unity compiles scripts with MSBuild", with authoritative `.csproj` and `.slnx` files, native NuGet `PackageReference`, and Unity-managed `global.json` and `NuGet.config`. It arrived in 7.0 alpha 23 and was experimental and opt-in in 6.7.

### Cited Findings
- MSBuild is "an explicit system where what's compiled is determined by authoritative project (.csproj) and solution (.slnx) files"; it "supports NuGet natively" via `<PackageReference>` and `<ProjectReference>`. Opt out with **Disable MSBuild Compilation** or `-disable-msbuild`. — [MSBuild compilation in Unity, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- Files:
  - `Main.EntryPoint.csproj`: created once, never overwritten.
  - `global.json`: Unity forces `sdk.version` to the bundled .NET SDK, `rollForward="latestMinor"`, and four SDK entries (`Unity.Sdk`, `Unity.EntryPoint.Sdk`, `Unity.Test.Sdk`, `Microsoft.Build.Traversal`).
  - `NuGet.config`: Unity forces a "Unity Source" package source, which must not be disabled.
  - `{project-name}.slnx`: custom solution folders are preserved.
  - `*.gen.csproj`: regenerated from asmdefs, not editable; hand-written `.csproj` files under `Assets` are picked up automatically.
  — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- Target frameworks: only `net10.0` for the .NET level and `netstandard2.1` otherwise; multi-targeting in one project is unsupported. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- NuGet policy: every restored package is checked, violations fail with `MSBU0006` or `MSBU0007`, and there is no opt-out; Unity resolves against its bundled BCL versions. NuGet is not an alternative to UPM for Editor or Engine functionality. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- The default restore engine bypasses MSBuild `Restore` targets; `-disable-nuget-restore` switches to MSBuild restore. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- `Directory.Build.props/targets` are off by default and need `ProjectSettings/enableDirectoryBuild.config`; `UnityProject.Build.props` is preferred. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- Analyzers: `<Analyzer Include=.../>` in `{AssemblyName}.Build.props`, a `PackageReference` in hand-written projects, or the `RoslynAnalyzer` asset label (global outside asmdef folders, scoped inside). — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- Unsupported: Web, Razor, Worker, WindowsDesktop and Blazor SDKs, F# and VB.NET, `<COMReference>`, and custom configurations in Editor builds. Outputs go to `Library/MSBuild/artifacts` and `Library/ScriptAssemblies`. — [same page](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/script-compilation/msbuild/unity)
- MSBuild became available in 7.0 alpha 23. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- Announced intent: MSBuild as a step toward compiling outside the Editor. — [Unite Seoul recap](https://unity.com/blog/unite-seoul-keynote-2026-recap)

### Gaps
- The policy rules behind `MSBU0006`/`MSBU0007` were not read.
- No documented full `dotnet build` workflow outside the Editor; only custom-configuration invocations are mentioned.
- Source generators have a separate page that was not read.

## 6. Breaking changes, removed APIs, package compatibility

### Takeaway
Unity markets Unity 7 as having "no breaking changes", but its own upgrade guide lists many source and behaviour breaks. I found no statement from UniTask, R3, Reflex, Addressables or Visual Scripting on Unity 7.

### Cited Findings
- "No breaking changes, no new language to learn"; Unity "has already tested compatibility with the 68 most popular Asset Store packages". The packages are not named. — [Unite Seoul recap](https://unity.com/blog/unite-seoul-keynote-2026-recap)
- The upgrade guide calls the change "largely source code compatible". — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- `BinaryFormatter` is obsolete in .NET 10; alternatives are JsonUtility, DataContractSerializer, System.Text.Json or BinaryReader/Writer. `ManagedDebugger` is unsupported. — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- Fast Enter Play Mode is the default for new projects from 6.6, and per the guide the only option from the Mono-free release; staff said "It's very likely Scene Reload will remain an option". Project Auditor 2.0.0 with Roslyn analyzers finds static-state problems. — [Upgrade Guide](https://discussions.unity.com/t/path-to-coreclr-2026-upgrade-guide/1714279)
- From 6.6: Burst is built into the engine, and embedded or local copies of the Burst package break; `com.unity.serialization` is deprecated; Dictionary fields serialise natively. — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- From 6.5: InstanceID APIs are obsolete errors (EntityId); Entities Journaling is deprecated. — [March 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-ecs-status-update-march-2026/1711852)
- Entities types are forwarded from the `Unity.Entities` package assembly so existing code keeps compiling (7000.0.0a11, as summarised by search). "ECS For All" is "still in progress" across several releases; Hierarchy without SubScenes "will not be in 7.0". — [a11 notes](https://unity.com/releases/editor/alpha/7000.0.0a11); [Unity 7.0 alpha thread](https://discussions.unity.com/t/unity-7-0-alpha-is-now-available/1738310)
- Third-party DLL failures are attributed to target-framework assumptions, dynamic code generation and native interop edge cases. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)

### Gaps
- UniTask, R3, Reflex: two searches found no Unity 7 or CoreCLR notes; their repositories and changelogs were not opened, so compatibility is unconfirmed either way.
- Addressables and Visual Scripting: nothing found.
- No consolidated "removed APIs" list for the 7000.0 beta was found.

## 7. Performance statements

### Takeaway
Unity publishes no JIT-versus-Mono, IL2CPP or Burst numbers; 7.0 targets parity only, with optimisation deferred to a later 7.x LTS.

### Cited Findings
- "We're only targeting performance parity in 7.0"; runtime, JIT and GC optimisation is deferred to the next 7.x LTS. — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)
- Major optimisation is delayed until the LTS "following Unity 7.0 in 2027". — [June 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-serialization-update-june-2026/1723299)
- The manual attributes worse-than-expected results to JIT warm-up and tiering, advises measuring startup separately from steady state, and recommends Burst alongside CoreCLR for hot code. — [CoreCLR back end, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/scripting-backends/coreclr)
- "Unity makes no performance or allocation guarantees for the .NET System libraries across Unity versions." — [.NET profile support, 7000.0](https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support)
- The only numbers found concern Fast Enter Play Mode, not the runtime: LORDNINE 16 s to 6 s, Boat Attack 4 s to 1 s, Deep Rock Galactic: Survivor 14 s to 3 s. — [Unite Seoul recap](https://unity.com/blog/unite-seoul-keynote-2026-recap)
- A user reported reload times similar to 6.5 in the 7.0 alpha (not a Unity claim). — [October 2026 update](https://discussions.unity.com/t/coreclr-scripting-and-net-update-october-2026/1738338)

### Inferences
- For a Burst and ECS rewrite, the runtime switch does not change the case for Burst in hot paths: Unity still positions Burst as the optimiser alongside CoreCLR, and gives no evidence that RyuJIT replaces it.

### Gaps
- No benchmark from Unity comparing CoreCLR JIT with Mono, IL2CPP or Burst was found.
