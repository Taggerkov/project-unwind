using System;
using System.Collections.Generic;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// Controller input per tick from a script in screen space, as <see cref="SimWorld.SetInput"/> takes it.
    /// Each token is a numpad digit (6 screen right, 5 neutral), optionally followed by +buttons
    /// (L M H U G A) and *ticks, as in "6*30 5 2 1 4+L".
    /// </summary>
    static class InputScript
    {
        /// <summary>The commands of a script, one per tick.</summary>
        public static InputCommand[] Parse(string script)
        {
            var commands = new List<InputCommand>();
            foreach (var token in script.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var (command, ticks) = Token(token);
                for (var i = 0; i < ticks; i++) commands.Add(command);
            }
            return commands.ToArray();
        }

        static (InputCommand command, int ticks) Token(string token)
        {
            var ticks = 1;
            var star = token.IndexOf('*');
            if (star >= 0)
            {
                ticks = int.Parse(token[(star + 1)..]);
                token = token[..star];
            }
            var digit = token[0] - '0';
            var buttons = Buttons.None;
            for (var i = 2; i < token.Length; i++) buttons |= Button(token[i]);
            return (new InputCommand { Direction = digit == 5 ? Direction.Neutral : (Direction)digit, Buttons = buttons }, ticks);
        }

        static Buttons Button(char letter) => letter switch
        {
            'L' => Buttons.Light,
            'M' => Buttons.Medium,
            'H' => Buttons.Heavy,
            'U' => Buttons.Unique,
            'G' => Buttons.Guard,
            'A' => Buttons.Ability,
            _ => throw new ArgumentException($"unknown button {letter}"),
        };
    }

    /// <summary>Recorded input of both controllers, one command per slot and tick; each script repeats once it runs out.</summary>
    sealed class InputLog
    {
        readonly InputCommand[] _p1;
        readonly InputCommand[] _p2;

        /// <summary>A log from one script per slot.</summary>
        public InputLog(string p1, string p2)
        {
            _p1 = InputScript.Parse(p1);
            _p2 = InputScript.Parse(p2);
        }

        /// <summary>Ticks until both scripts have run once.</summary>
        public int Length => Math.Max(_p1.Length, _p2.Length);

        /// <summary>What a slot's controller holds on a tick of the log; neutral for an empty script.</summary>
        public InputCommand At(int slot, int tick)
        {
            var commands = slot == 0 ? _p1 : _p2;
            return commands.Length == 0 ? default : commands[tick % commands.Length];
        }
    }
}
