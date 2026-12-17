using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unwind.Presentation;

namespace Unwind.Tests
{
    /// <summary>Reads what the fight overlay shows: its serialized parts, found by their field names, and the values written to them.</summary>
    public sealed class HudProbe
    {
        static readonly int HealthId = Shader.PropertyToID("_Health");

        readonly CombatHud _hud;

        /// <summary>A probe of the running game's overlay.</summary>
        public HudProbe(CombatHud hud) => _hud = hud;

        /// <summary>The round timer as shown.</summary>
        public string TimerText => Field<TMP_Text>(_hud, "roundTimerText").text;

        /// <summary>The health a bar shows, 0 to 1.</summary>
        public float Health(int slot)
        {
            var bar = Field<HealthBar>(_hud, slot == 0 ? "combatant0HealthBar" : "combatant1HealthBar");
            return Field<Image>(bar, "image").material.GetFloat(HealthId);
        }

        /// <summary>Opacity of the indicator of round <paramref name="round"/> (1 or 2) won by <paramref name="slot"/>.</summary>
        public float RoundIndicator(int slot, int round)
        {
            var counter = Field<RoundCounter>(_hud, slot == 0 ? "combatant0RoundCounter" : "combatant1RoundCounter");
            return Field<Image>(counter, round == 1 ? "round1Indicator" : "round2Indicator").canvasRenderer.GetAlpha();
        }

        static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }
}
