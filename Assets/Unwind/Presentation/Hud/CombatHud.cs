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

        DuelGraphic _frame;
        readonly TMP_Text[] _status = new TMP_Text[2];
        readonly TMP_Text[] _stance = new TMP_Text[2];
        readonly TMP_Text[] _reserve = new TMP_Text[2];
        readonly TMP_Text[] _badge = new TMP_Text[2];

        void Layout()
        {
            _frame = new GameObject("Duel frame", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<DuelGraphic>();
            _frame.raycastTarget = false;
            var root = _frame.rectTransform;
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            root.anchoredPosition = new Vector2(0,-18);
            root.sizeDelta = new Vector2(1920, 200);
            // Move the existing shader bars, timer and win lights into one coordinate system.
            foreach (var image in GetComponentsInChildren<UnityEngine.UI.Image>(true))
                image.enabled = false;
            Label("Timer", 960, 82, 130, 62, roundTimerText);
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                Bar(i).Layout(root, right);
                (right ? combatant1RoundCounter : combatant0RoundCounter).Layout(root, right);
                _badge[i] = Label("Player", right ? 1833 : 87, 80, 90, 30);
                var name = Label("Name", right ? 1630 : 290, 35, 300, 30);
                name.alignment = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                _status[i] = name;
                _stance[i] = Label("Stance", right ? 1210 : 710, 36, 260, 25);
                _stance[i].alignment = right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                _reserve[i] = Label("Stamina", right ? 1231 : 689, 117, 75, 24);
            }
        }

        TMP_Text Label(string title, float x, float y, float width, int size, TMP_Text label = null)
        {
            if (!label) label = new GameObject(title, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            Position(label.rectTransform, _frame.rectTransform, x, y, width, size * 1.5f);
            label.font = roundTimerText.font;
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.margin = Vector4.zero;
            label.color = new Color32(255,244,218,255);
            label.raycastTarget = false;
            return label;
        }

        internal static void Position(RectTransform item, RectTransform parent, float x, float y, float w, float h)
        {
            item.SetParent(parent, false);
            item.anchorMin = item.anchorMax = new Vector2(0,1);
            item.pivot = Vector2.one * .5f;
            item.anchoredPosition3D = new Vector3(x,-y);
            item.sizeDelta = new Vector2(w,h);
            item.localScale = Vector3.one;
            item.localRotation = Quaternion.identity;
        }

        public void ShowMeter(int slot, in Endurance meter, bool cpu, DuelRole role)
        {
            _frame.Meter(slot, (float)meter.Reserve / Endurance.Full, meter.Guarded);
            _badge[slot].text = cpu ? "CPU" : slot == 0 ? "P1" : "P2";
            _status[slot].text = role switch
            {
                DuelRole.Caught => cpu ? "CAUGHT" : "BREAK   K / RT",
                DuelRole.Break => "BREAK",
                DuelRole.Toss => "THROW",
                DuelRole.Riposte => "RIPOSTE",
                DuelRole.Down => "DOWN",
                DuelRole.RisingStrike => "RISING SHIELD",
                DuelRole.Retreat => "ROLL BACK",
                _ => "R E D E E M E R"
            };
            _stance[slot].text = meter.Guarded ? "GUARDED" : "UNGUARDED";
            _stance[slot].color = meter.Guarded ? DuelGraphic.Ice : DuelGraphic.Gold;
            _reserve[slot].SetText("{0}", meter.Reserve / 60);
        }

        int _shownSeconds = -1;

        /// <summary>Shows the overlay with the timer and rounds won of <paramref name="match"/>, no animation.</summary>
        public void Show(in MatchState match)
        {
            gameObject.SetActive(true);
            if (!_frame) Layout();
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
            roundTimerText.color = seconds <= 10 ? new Color32(255,119,98,255) : DuelGraphic.Gold;
            roundTimerText.SetText("{0}", seconds);
        }

        /// <summary>Follows whether a fighter is in hitstun, which holds back the gold catch-up of its bar.</summary>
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
