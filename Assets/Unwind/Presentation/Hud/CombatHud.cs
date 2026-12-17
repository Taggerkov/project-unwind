using TMPro;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>The fight overlay: round timer, both health bars and both round counters. Indexed by slot (0 is player one).</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text roundTimerText;

        [Header("Health Bars")]
        [SerializeField] private HealthBar combatant0HealthBar;
        [SerializeField] private HealthBar combatant1HealthBar;

        [Header("Round Counter")]
        [SerializeField] private RoundCounter combatant0RoundCounter;
        [SerializeField] private RoundCounter combatant1RoundCounter;

        int _shownSeconds = -1;

        /// <summary>Shows the overlay with the timer and rounds won of <paramref name="match"/>, no animation.</summary>
        public void Show(in MatchState match)
        {
            gameObject.SetActive(true);
            combatant0RoundCounter.SetInstant(match.RoundsP1);
            combatant1RoundCounter.SetInstant(match.RoundsP2);
            _shownSeconds = -1;
            ShowTimer(match.TimerTicks);
        }

        /// <summary>Sets a fighter's health bar at once, no animation.</summary>
        /// <param name="slot">Fighter.</param>
        /// <param name="healthFraction">Health left, 0 to 1.</param>
        /// <param name="inHitstun">Whether the fighter is in hitstun.</param>
        public void SetHealth(int slot, float healthFraction, bool inHitstun) => Bar(slot).SetInstant(healthFraction, inHitstun);

        /// <summary>Hides the overlay.</summary>
        public void Hide() => gameObject.SetActive(false);

        /// <summary>Clears the round counters for a new match.</summary>
        public void ResetMatch()
        {
            combatant0RoundCounter.SetInstant(0);
            combatant1RoundCounter.SetInstant(0);
        }

        /// <summary>Fills both health bars for a new round.</summary>
        public void ResetRound()
        {
            SetHealth(0, 1f, false);
            SetHealth(1, 1f, false);
        }

        /// <summary>Shows the timer as whole seconds rounded up; the text changes only when that number does.</summary>
        public void ShowTimer(int ticks)
        {
            var seconds = (ticks + MatchConfig.TicksPerSecond - 1) / MatchConfig.TicksPerSecond;
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            roundTimerText.SetText("{0}", seconds);
        }

        /// <summary>Follows whether a fighter is in hitstun, which holds back the red catch-up of its bar.</summary>
        public void TrackStun(int slot, bool inHitstun) => Bar(slot).TrackStun(inHitstun);

        /// <summary>Shows the health a fighter has left after being hit.</summary>
        public void ShowHit(int slot, float healthFraction) => Bar(slot).ShowHit(healthFraction);

        /// <summary>Lights the indicator of a round won.</summary>
        /// <param name="slot">Winner.</param>
        /// <param name="wins">Rounds the winner has now.</param>
        public void ShowRoundWon(int slot, int wins) => (slot == 0 ? combatant0RoundCounter : combatant1RoundCounter).ShowWin(wins);

        /// <summary>Advances the health bar animations by <paramref name="deltaSeconds"/> of unscaled time.</summary>
        public void Tick(float deltaSeconds)
        {
            combatant0HealthBar.Tick(deltaSeconds);
            combatant1HealthBar.Tick(deltaSeconds);
        }

        HealthBar Bar(int slot) => slot == 0 ? combatant0HealthBar : combatant1HealthBar;
    }
}
