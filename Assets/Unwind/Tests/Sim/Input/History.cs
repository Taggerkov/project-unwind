using System;
using Unity.Collections;

namespace Unwind.Sim.Tests.Input
{
    /// <summary>
    /// An input history built from a script, oldest tick first. Each token is a numpad digit in
    /// character space (5 neutral), optionally followed by +buttons (L M H U G A) and *ticks,
    /// as in "4*30 5 6+L".
    /// </summary>
    sealed class History : IDisposable
    {
        NativeArray<InputSample> _ring;

        public InputView View { get; }

        History(string script, sbyte facing)
        {
            _ring = new NativeArray<InputSample>(InputView.Capacity, Allocator.Persistent);
            var cursor = default(InputCursor);
            foreach (var token in script.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var (command, ticks) = Parse(token, facing);
                for (var i = 0; i < ticks; i++) cursor = InputRing.Push(_ring, cursor, command);
            }
            View = new InputView(_ring, cursor, facing);
        }

        public static History Of(string script, sbyte facing = 1) => new History(script, facing);

        public void Dispose() => _ring.Dispose();

        static (InputCommand command, int ticks) Parse(string token, sbyte facing)
        {
            var ticks = 1;
            var star = token.IndexOf('*');
            if (star >= 0)
            {
                ticks = int.Parse(token[(star + 1)..]);
                token = token[..star];
            }
            var digit = token[0] - '0';
            var direction = digit == 5 ? Direction.Neutral : (Direction)digit;
            var buttons = Buttons.None;
            for (var i = 2; i < token.Length; i++) buttons |= Button(token[i]);
            return (new InputCommand { Direction = Directions.Mirror(direction, facing), Buttons = buttons }, ticks);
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
}
