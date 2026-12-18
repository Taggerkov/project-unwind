using System.Collections.Generic;
using System.Linq;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>
    /// Authors one move: how it is entered and cancelled, then its script, written in order as a
    /// sequence of instant steps and poses. Every method returns the builder so a move reads as one chain.
    /// </summary>
    public sealed partial class MoveBuilder
    {
        internal DuelRole Role;
        public MoveBuilder As(DuelRole role)
        {
            Role = role;
            return this;
        }

        internal byte Cost;
        internal bool Swap;

        /// <summary>Stamina spent and stance change on accepted entry.</summary>
        public MoveBuilder Effort(byte cost, bool swap = false)
        {
            Cost = cost;
            Swap = swap;
            return this;
        }

        internal readonly short Id;
        internal readonly string Name;
        internal MoveCategory Category;
        internal MoveCommit Commit = MoveCommit.Active;
        internal Posture EntryPosture = Posture.Standing;
        internal StunGate StunGate = StunGate.NotStunned;
        internal bool IsFollowUp;
        internal bool NeedsAirAction;
        internal readonly List<InputCondition[]> Inputs = new();
        internal readonly List<short> Gatlings = new();
        internal readonly List<short> WhiffCancels = new();

        internal MoveBuilder(short id, string name, MoveCategory category)
        {
            Id = id;
            Name = name;
            Category = category;
        }

        /// <summary>Posture needed to enter; Standing unless set, Any for none.</summary>
        public MoveBuilder From(Posture posture)
        {
            EntryPosture = posture;
            return this;
        }

        /// <summary>Makes the move transparent to every other move, as idle and walking are. Moves are Active unless set.</summary>
        public MoveBuilder NeutralCommit()
        {
            Commit = MoveCommit.Neutral;
            return this;
        }

        /// <summary>Stun states in which the move may be entered; outside stun unless set.</summary>
        public MoveBuilder EnterWhen(StunGate gate)
        {
            StunGate = gate;
            return this;
        }

        /// <summary>Entered only from another move's gatling or whiff-cancel list.</summary>
        public MoveBuilder FollowUp()
        {
            IsFollowUp = true;
            return this;
        }

        /// <summary>Entered only with an air action left.</summary>
        public MoveBuilder RequiresAirAction()
        {
            NeedsAirAction = true;
            return this;
        }

        /// <summary>Adds an input: the motion, with the buttons pressed on it (none for the motion alone).</summary>
        public MoveBuilder Input(Motion motion, Buttons buttons = Buttons.None) => Input((motion, buttons));

        /// <summary>Adds an input made of several conditions that must hold at once.</summary>
        public MoveBuilder Input(params (Motion motion, Buttons buttons)[] conditions)
        {
            Inputs.Add(conditions.Select(c => new InputCondition { Motion = c.motion, Buttons = c.buttons }).ToArray());
            return this;
        }

        /// <summary>Moves this one cancels into once a hit connects, on hit or block.</summary>
        public MoveBuilder GatlingInto(params short[] moves)
        {
            Gatlings.AddRange(moves);
            return this;
        }

        /// <summary>Moves this one cancels into from recovery when nothing connected.</summary>
        public MoveBuilder WhiffCancelInto(params short[] moves)
        {
            WhiffCancels.AddRange(moves);
            return this;
        }
    }
}
