using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using Unwind.Content;
using Unwind.Sim.Tests.Input;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>One fighter's move components driven by the pure move functions, without a world.</summary>
    sealed class MoveHarness : IDisposable
    {
        readonly BlobAssetReference<MoveSetBlob> _set;
        readonly bool _ownsSet;
        History _history;

        public MoveActor A;
        public MoveEnv Env;

        public MoveHarness(BlobAssetReference<MoveSetBlob> set, bool ownsSet = true, string input = "5")
        {
            _set = set;
            _ownsSet = ownsSet;
            A = new MoveActor
            {
                State = new MoveState { MoveId = -1, LastMoveId = -1, Flags = MoveFlags.TurningEnabled },
                Runtime = MoveRuntime.Begin(Direction.Neutral, Direction.Neutral, Buttons.None),
                Body = new Body { Facing = 1, Grounded = true },
            };
            A.Body.ResetOverrides();
            Env.Stats = Redeemer.Stats;
            Input(input);
        }

        public ref MoveSetBlob Set => ref _set.Value;

        /// <summary>Replaces the input history (see <see cref="History"/> for the script).</summary>
        public void Input(string script)
        {
            _history?.Dispose();
            _history = History.Of(script, A.Body.Facing);
            Env.Input = _history.View;
        }

        public void Start(short move) => MoveLifecycle.Start(ref A, ref Set, MoveChoice.Forced(move), Env);

        /// <summary>One tick of the running move. True when it ended.</summary>
        public bool Tick()
        {
            if (!MoveProgram.Tick(ref A, ref Set.Moves[A.State.MoveId], Env)) return false;
            MoveLifecycle.End(ref A);
            return true;
        }

        public MoveChoice Choose() => CancelRules.Choose(ref Set, A.State, EntryGate.Of(A.State, Env.Stats), Env.Input);

        /// <summary>
        /// Starts <paramref name="move"/> and records each tick it occupies as runs of "pose phase", with
        /// '*' when a hit is offered, as in "100S*x3". Stops when the move ends or after
        /// <paramref name="maxTicks"/> ticks.
        /// </summary>
        public string Trace(short move, int maxTicks = 400)
        {
            var ticks = new List<string>();
            Start(move);
            while (A.State.MoveId == move && ticks.Count < maxTicks)
            {
                ticks.Add($"{A.State.PoseId}{A.State.Phase.ToString()[0]}{(A.Hit.Enabled ? "*" : "")}");
                if (Tick()) break;
            }
            return RunLength(ticks);
        }

        static string RunLength(List<string> ticks)
        {
            var text = new StringBuilder();
            for (var i = 0; i < ticks.Count;)
            {
                var run = 1;
                while (i + run < ticks.Count && ticks[i + run] == ticks[i]) run++;
                if (text.Length > 0) text.Append(' ');
                text.Append(ticks[i]).Append('x').Append(run);
                i += run;
            }
            return text.ToString();
        }

        public void Dispose()
        {
            _history?.Dispose();
            if (_ownsSet) _set.Dispose();
        }
    }
}
