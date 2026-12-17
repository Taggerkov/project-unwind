using System;
using System.Collections.Generic;
using Unwind.Sim;

namespace Unwind.Content
{
    public sealed partial class MoveBuilder
    {
        const string EndLabel = "<end>";

        internal readonly List<MoveInstruction> Program = new();
        internal readonly List<HitSpec> Hits = new();
        readonly Dictionary<string, short> _labels = new();
        readonly List<(int at, string label)> _jumps = new();
        int _loops;

        /// <summary>Shows <paramref name="pose"/> for <paramref name="ticks"/> ticks (at least one) before the script goes on.</summary>
        public MoveBuilder Pose(PoseRef pose, MoveOperand ticks) =>
            Emit(new MoveInstruction { Op = MoveOp.Pose, Kind = (byte)pose.Source, Pose = pose.Id, A = ticks });

        /// <summary>Runs <paramref name="body"/> over and over; the move then only ends by a cancel or a reaction.</summary>
        public MoveBuilder Loop(Action<MoveBuilder> body)
        {
            var start = $"<loop{_loops++}>";
            Label(start);
            body(this);
            return Goto(start);
        }

        /// <summary>Shows <paramref name="pose"/> one tick at a time until the fighter has landed, then goes on.</summary>
        public MoveBuilder WaitForLanding(PoseRef pose)
        {
            var check = $"<loop{_loops++}>";
            var landed = $"<loop{_loops++}>";
            return Label(check).BranchIf(MoveCondition.Landed, landed).Pose(pose, 1).Goto(check).Label(landed);
        }

        /// <summary>Names the position of the next step, as a target for <see cref="Goto"/> and <see cref="BranchIf"/>.</summary>
        public MoveBuilder Label(string name)
        {
            if (!_labels.TryAdd(name, (short)Program.Count)) throw new InvalidOperationException($"{Name}: label {name} defined twice");
            return this;
        }

        /// <summary>Continues at <paramref name="label"/>.</summary>
        public MoveBuilder Goto(string label) => Jump(new MoveInstruction { Op = MoveOp.Goto }, label);

        /// <summary>Continues at <paramref name="label"/> when the condition holds; <paramref name="operand"/> is its threshold where it has one.</summary>
        public MoveBuilder BranchIf(MoveCondition condition, string label, MoveOperand operand = default) =>
            Jump(new MoveInstruction { Op = MoveOp.BranchIf, Kind = (byte)condition, A = operand }, label);

        /// <summary>Ends the move here.</summary>
        public MoveBuilder End() => Goto(EndLabel);

        /// <summary>Enters the active phase: an offered hit now strikes.</summary>
        public MoveBuilder BeginActive() => Emit(new MoveInstruction { Op = MoveOp.SetPhase, Kind = (byte)CombatPhase.Active });
        /// <summary>Enters the recovery phase.</summary>
        public MoveBuilder BeginRecovery() => Emit(new MoveInstruction { Op = MoveOp.SetPhase, Kind = (byte)CombatPhase.Recovery });

        /// <summary>Offers <paramref name="hit"/> until <see cref="ClearHit"/> or the end of the move; it strikes only in the active phase.</summary>
        public MoveBuilder Hit(in HitSpec hit)
        {
            Hits.Add(hit);
            return Emit(new MoveInstruction { Op = MoveOp.SetHit, Index = (short)(Hits.Count - 1) });
        }

        /// <summary>Withdraws the offered hit.</summary>
        public MoveBuilder ClearHit() => Emit(MoveOp.ClearHit);

        /// <summary>Adds an impulse, X forward.</summary>
        public MoveBuilder AddVelocity(MoveOperand forward, MoveOperand up) =>
            Emit(new MoveInstruction { Op = MoveOp.AddVelocity, A = forward, B = up });

        /// <summary>Adds the jump impulse of the current jump kind.</summary>
        public MoveBuilder AddJumpVelocity() => Emit(MoveOp.AddJumpVelocity);

        /// <summary>From the next tick on, drives the forward velocity toward <paramref name="speed"/> at <paramref name="acceleration"/> per second.</summary>
        public MoveBuilder Drive(MoveOperand speed, MoveOperand acceleration) =>
            Emit(new MoveInstruction { Op = MoveOp.DriveVelocity, A = speed, B = acceleration });

        /// <summary>From the next tick on, multiplies the horizontal velocity by <paramref name="factor"/> each tick.</summary>
        public MoveBuilder ScaleVelocityEachTick(MoveOperand factor) => Emit(new MoveInstruction { Op = MoveOp.ScaleVelocity, A = factor });

        /// <summary>Zeroes the free velocity.</summary>
        public MoveBuilder HaltMomentum() => Emit(MoveOp.HaltMomentum);

        /// <summary>Scales friction for the rest of the move and turns it on.</summary>
        public MoveBuilder FrictionScale(float scale) => Emit(new MoveInstruction { Op = MoveOp.FrictionScale, A = scale });

        /// <summary>Normal friction again.</summary>
        public MoveBuilder RestoreFriction() => FrictionScale(1);

        /// <summary>No friction for the rest of the move.</summary>
        public MoveBuilder DisableFriction() => Emit(MoveOp.DisableFriction);
        /// <summary>No gravity for the rest of the move.</summary>
        public MoveBuilder DisableGravity() => Emit(MoveOp.DisableGravity);
        /// <summary>Gravity again.</summary>
        public MoveBuilder RestoreGravity() => Emit(MoveOp.RestoreGravity);

        /// <summary>Ignores ground contact for <paramref name="ticks"/> ticks so the fighter can leave it.</summary>
        public MoveBuilder ForceUnground(int ticks = 1) => Emit(new MoveInstruction { Op = MoveOp.ForceUnground, A = ticks });

        /// <summary>Changes the fighter's posture.</summary>
        public MoveBuilder Become(Posture posture) => Emit(new MoveInstruction { Op = MoveOp.SetPosture, Kind = (byte)posture });

        /// <summary>Closes the kara window now.</summary>
        public MoveBuilder CloseKaraWindow() => Emit(MoveOp.CloseKaraWindow);
        /// <summary>From now on any combat move cancels this one.</summary>
        public MoveBuilder EnableIasa() => Emit(MoveOp.EnableIasa);
        /// <summary>Uses one air action.</summary>
        public MoveBuilder UseAirAction() => Emit(MoveOp.UseAirAction);
        /// <summary>Gives back every air action.</summary>
        public MoveBuilder ResetAirActions() => Emit(MoveOp.ResetAirActions);

        /// <summary>Takes the jump kind from the stick at entry: 7 backward, 9 forward, else neutral.</summary>
        public MoveBuilder JumpKindFromEntry() => Emit(MoveOp.JumpKindFromEntry);

        /// <summary>Plays sound <paramref name="index"/> of the character's audio sheet whenever this move deals a hit.</summary>
        public MoveBuilder SoundOnHit(short index) => Emit(new MoveInstruction { Op = MoveOp.SoundOnHit, Index = index });

        /// <summary>From the next tick on, ends the move when its input's button or direction is let go.</summary>
        public MoveBuilder EndOnRelease() => Emit(MoveOp.EndOnRelease);

        /// <summary>Starts <paramref name="move"/> when the fighter lands.</summary>
        public MoveBuilder OnLandStart(short move) => Emit(new MoveInstruction { Op = MoveOp.LandInto, Index = move });

        /// <summary>The script with every label resolved to an instruction index.</summary>
        internal MoveInstruction[] ResolvedProgram()
        {
            var program = Program.ToArray();
            foreach (var (at, label) in _jumps)
            {
                if (label == EndLabel) program[at].Index = (short)program.Length;
                else if (_labels.TryGetValue(label, out var target)) program[at].Index = target;
                else throw new InvalidOperationException($"{Name}: unknown label {label}");
            }
            return program;
        }

        MoveBuilder Emit(MoveOp op) => Emit(new MoveInstruction { Op = op });

        MoveBuilder Emit(in MoveInstruction instruction)
        {
            Program.Add(instruction);
            return this;
        }

        MoveBuilder Jump(in MoveInstruction instruction, string label)
        {
            _jumps.Add((Program.Count, label));
            return Emit(instruction);
        }
    }
}
