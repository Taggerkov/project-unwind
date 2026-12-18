using Cysharp.Threading.Tasks;
using Unwind.Presentation;
using Unwind.Sim;
using Unwind.Telemetry;

namespace Unwind.App
{
    /// <summary>
    /// A loaded combat session: the simulation, who drives each fighter, and the presenter showing it.
    /// Owns everything it loaded and releases it in <see cref="DisposeAsync"/>.
    /// </summary>
    public sealed class CombatSession
    {
        readonly CombatPresenter _presenter;
        readonly CleanupStack _cleanup;

        /// <summary>A session over loaded resources; <paramref name="cleanup"/> releases all of them.</summary>
        public CombatSession(SimWorld sim, SlotControllers controllers, CombatPresenter presenter, CleanupStack cleanup, MatchInfo info)
        {
            Sim = sim;
            Info = info;
            Controllers = controllers;
            _presenter = presenter;
            _cleanup = cleanup;
        }

        internal MatchInfo Info { get; }

        /// <summary>The simulation.</summary>
        public SimWorld Sim { get; }

        /// <summary>Who drives each fighter.</summary>
        public SlotControllers Controllers { get; }

        /// <summary>True once the match is decided.</summary>
        public bool IsOver => Sim.State.Phase == MatchPhase.Over;

        /// <summary>Starts the match: devices forget what they latched and the next step begins round one.</summary>
        public void Start()
        {
            Controllers.FlushDevices();
            Sim.StartMatch();
        }

        /// <summary>One simulation step: the players' input, the step, then the presenter follows it.</summary>
        public void Step()
        {
            Controllers.WriteInputs();
            Sim.Step();
            _presenter.AfterStep();
        }

        /// <summary>Draws a frame at <paramref name="alpha"/> between the last two steps.</summary>
        public void Render(float alpha) => _presenter.Render(alpha);

        /// <summary>Stops showing the match: the overlay and the development overlays hide, the camera stops following.</summary>
        public void Hide() => _presenter.Unbind();

        /// <summary>Releases everything the session loaded and built, newest first.</summary>
        public UniTask DisposeAsync() => _cleanup.UnwindAsync();
    }
}
