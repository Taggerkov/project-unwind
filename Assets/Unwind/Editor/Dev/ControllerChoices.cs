using System.Collections.Generic;
using Unwind.App;
using Unwind.Input;

namespace Unwind.Editor.Dev
{
    /// <summary>The controllers a fighter can be given: nobody, the CPU, or one of the joined players, with their labels.</summary>
    internal sealed class ControllerChoices
    {
        readonly SlotControl[] _controls;

        ControllerChoices(SlotControl[] controls, string[] labels)
        {
            _controls = controls;
            Labels = labels;
        }

        /// <summary>Labels in the order of the choices.</summary>
        public string[] Labels { get; }

        /// <summary>The choice at <paramref name="index"/>.</summary>
        public SlotControl this[int index] => _controls[index];

        /// <summary>The choices given the joined players.</summary>
        public static ControllerChoices Of(IReadOnlyList<PlayerLinker> players)
        {
            var controls = new SlotControl[players.Count + 2];
            var labels = new string[controls.Length];
            controls[0] = SlotControl.Idle;
            labels[0] = "None";
            controls[1] = SlotControl.Cpu;
            labels[1] = "CPU";
            for (var i = 0; i < players.Count; i++)
            {
                controls[i + 2] = SlotControl.Of(players[i].PlayerIndex);
                labels[i + 2] = $"Player {players[i].PlayerIndex + 1} ({players[i].DeviceName})";
            }
            return new ControllerChoices(controls, labels);
        }

        /// <summary>Index of <paramref name="control"/> among the choices; 0 (none) when it is not one of them.</summary>
        public int IndexOf(SlotControl control)
        {
            var index = System.Array.IndexOf(_controls, control);
            return index < 0 ? 0 : index;
        }
    }
}
