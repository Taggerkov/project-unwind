using Unwind.Presentation;
using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>Whether the development overlays (hitboxes and the input history) are shown. Both are hidden by default; either may be absent.</summary>
    public sealed class DevOverlays
    {
        readonly HitboxOverlay _boxes;
        readonly InputHistoryOverlay _inputs;

        /// <summary>Toggles for the given overlays; null for an overlay the scene lacks.</summary>
        public DevOverlays(HitboxOverlay boxes, InputHistoryOverlay inputs)
        {
            _boxes = boxes;
            _inputs = inputs;
        }

        /// <summary>Whether the hitboxes and hurtboxes are drawn.</summary>
        public bool BoxesShown { get; private set; }

        /// <summary>Whether the input history is listed during a match.</summary>
        public bool InputHistoryShown { get; private set; }

        /// <summary>Shows or hides the boxes.</summary>
        public void ShowBoxes(bool shown)
        {
            BoxesShown = shown;
            if (_boxes) _boxes.gameObject.SetActive(shown);
        }

        /// <summary>Shows or hides the input history; shown, it lists the fighters of <paramref name="sim"/> that have a controller.</summary>
        /// <param name="shown">Whether to show it.</param>
        /// <param name="sim">The match being shown, or null outside a match.</param>
        public void ShowInputHistory(bool shown, SimWorld sim)
        {
            InputHistoryShown = shown;
            if (!_inputs) return;
            if (shown && sim != null) _inputs.Show(IsControlled(sim, 0), IsControlled(sim, 1));
            else _inputs.Hide();
        }

        /// <summary>Applies the toggles to a match the presenter has just bound, which shows the input history by default.</summary>
        public void AfterBind(SimWorld sim)
        {
            ShowBoxes(BoxesShown);
            if (!InputHistoryShown) ShowInputHistory(false, sim);
        }

        static bool IsControlled(SimWorld sim, int slot) => sim.Get<Combatant>(sim.Fighter(slot)).Controller != ControllerKind.None;
    }
}
