using Reflex.Core;
using Reflex.Enums;
using UnityEngine;
using Unwind.Audio;
using Unwind.Input;
using Unwind.Presentation;
using Unwind.Telemetry;
using Unwind.UI;
using AudioSettings = Unwind.Audio.AudioSettings;
using Resolution = Reflex.Enums.Resolution;

namespace Unwind.App
{
    /// <summary>
    /// The composition root, on the root scope prefab: builds every service by hand, in dependency order,
    /// when the root container is built, then starts telemetry and the game flow. Services are disposed in
    /// reverse order when the container is (on quit, and on code unload through <see cref="CodeUnload"/>).
    /// No other assembly knows the container.
    /// </summary>
    public sealed class GameInstaller : MonoBehaviour, IInstaller
    {
        [Tooltip("Size of the audio source pool.")]
        [SerializeField] private AudioSettings audioSettings;

        [Tooltip("The menu and combat playlists.")]
        [SerializeField] private MusicSettings musicSettings;

        [Tooltip("Menu sounds and cursor colours. Optional: without it the menus are silent and use the default colours.")]
        [SerializeField] private UISettings uiSettings;

        /// <summary>Registers every service, each built eagerly from those registered before it.</summary>
        public void InstallBindings(ContainerBuilder builder)
        {
            var ui = uiSettings ? uiSettings : DefaultUISettings();
            Add(builder, _ => new GlobalSystems());
            Add<IAudioPlayer>(builder, _ => new AudioPlayer(audioSettings));
            Add<IMusicPlayer>(builder, c => new MusicPlayer(c.Resolve<IAudioPlayer>(), musicSettings, new System.Random()));
            Add(builder, c => new PlayerRegistry(c.Resolve<GlobalSystems>().PlayerInputManager));
            Add(builder, c => new UIManager(c.Resolve<PlayerRegistry>(), c.Resolve<IAudioPlayer>(), ui, c.Resolve<GlobalSystems>().TransitionOverlay));
            Add(builder, c => new MainMenuScreen(c.Resolve<GlobalSystems>().MainMenuCanvas));
            Add(builder, c => new CombatantSelectScreen(c.Resolve<GlobalSystems>().CharacterSelectCanvas));
            Add(builder, _ => new KerygmaTelemetry());
            Add(builder, c => Presenter(c.Resolve<GlobalSystems>(), c.Resolve<IAudioPlayer>()));
            Add(builder, c => new DevOverlays(c.Resolve<GlobalSystems>().HitboxOverlay, c.Resolve<GlobalSystems>().InputHistoryOverlay));
            Add(builder, c => new TickDriver(c.Resolve<KerygmaTelemetry>()));
            Add(builder, _ => new CharacterRegistry());
            Add(builder, c => new CombatSessionLoader(c.Resolve<CharacterRegistry>(), c.Resolve<PlayerRegistry>(),
                c.Resolve<IAudioPlayer>(), c.Resolve<CombatPresenter>(), c.Resolve<DevOverlays>()));
            Add(builder, c => new GameDirector(c.Resolve<UIManager>(), c.Resolve<MainMenuScreen>(), c.Resolve<CombatantSelectScreen>(),
                c.Resolve<IMusicPlayer>(), c.Resolve<CombatSessionLoader>(), c.Resolve<TickDriver>(), c.Resolve<KerygmaTelemetry>()));
            Add(builder, c => new DevControls(c.Resolve<GameDirector>(), c.Resolve<TickDriver>(), c.Resolve<PlayerRegistry>(), c.Resolve<DevOverlays>()));
            builder.OnContainerBuilt += Start;
        }

        static void Start(Container container)
        {
            container.Resolve<KerygmaTelemetry>().Start();
            container.Resolve<GameDirector>().Start();
        }

        static CombatPresenter Presenter(GlobalSystems systems, IAudioPlayer audio) =>
            new(systems.Camera, systems.Hud, audio, Application.isEditor ? systems.HitboxOverlay : null, Application.isEditor ? systems.InputHistoryOverlay : null);

        static UISettings DefaultUISettings()
        {
            Debug.LogWarning($"{nameof(GameInstaller)}: {nameof(uiSettings)} is not set; menu sounds are off.");
            return ScriptableObject.CreateInstance<UISettings>();
        }

        /// <summary>Registers a singleton built eagerly by <paramref name="factory"/>; the container disposes it if it is disposable.</summary>
        static void Add<T>(ContainerBuilder builder, System.Func<Container, T> factory) =>
            builder.RegisterFactory(factory, Lifetime.Singleton, Resolution.Eager);
    }
}
