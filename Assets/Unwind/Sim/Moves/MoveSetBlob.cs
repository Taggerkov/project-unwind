using Unity.Entities;

namespace Unwind.Sim
{
    public enum DuelRole : byte
    {
        Standard, Low, Trip, Overhead, GuardPress, OpenHook, Parry, Riposte, Grab, Break,
        Down, Rise, Retreat, RisingStrike, Caught, Toss
    }

    /// <summary>One condition of an input entry: a motion, and the buttons pressed with it (None for the motion alone).</summary>
    public struct InputCondition
    {
        /// <summary>Motion asked for.</summary>
        public Motion Motion;
        /// <summary>Buttons pressed with it, or None.</summary>
        public Buttons Buttons;
    }

    /// <summary>One way to enter a move: every condition must hold at once.</summary>
    public struct InputEntry
    {
        /// <summary>Conditions that must all hold.</summary>
        public BlobArray<InputCondition> Conditions;
        /// <summary>Priority among matching entries and moves: the sum of the conditions' specificity.</summary>
        public int Score;
        /// <summary>Buttons of the first condition that has any; what a negative edge waits for.</summary>
        public Buttons AnchorButtons;
        /// <summary>First condition's motion that asks for input; gives the entry direction.</summary>
        public Motion AnchorMotion;
    }

    /// <summary>Everything about one move: how it is entered, how it cancels, and the program it runs.</summary>
    public struct MoveDef
    {
        /// <summary>Display and lookup name.</summary>
        public BlobString Name;
        /// <summary><see cref="MoveNames.Hash"/> of the name.</summary>
        public uint NameHash;
        public DuelRole Role;
        public byte Cost;
        public bool Swap;
        /// <summary>Cancel ladder category.</summary>
        public MoveCategory Category;
        /// <summary>Neutral or active commit.</summary>
        public MoveCommit Commit;
        /// <summary>Posture needed to enter; Any for none.</summary>
        public Posture Posture;
        /// <summary>Stun states that allow entry.</summary>
        public StunGate StunGate;
        /// <summary>Entered only from a gatling or whiff-cancel list, never from plain input.</summary>
        public bool FollowUp;
        /// <summary>Entered only while the fighter has an air action left.</summary>
        public bool NeedsAirAction;
        /// <summary>Alternatives: the move matches when any entry matches.</summary>
        public BlobArray<InputEntry> Inputs;
        /// <summary>Moves this one cancels into once a hit connects (hit or block).</summary>
        public BlobArray<short> Gatlings;
        /// <summary>Moves this one cancels into from recovery when nothing connected.</summary>
        public BlobArray<short> WhiffCancels;
        /// <summary>The script, one instruction per step.</summary>
        public BlobArray<MoveInstruction> Program;
        /// <summary>Hits the program offers with <see cref="MoveOp.SetHit"/>.</summary>
        public BlobArray<HitSpec> Hits;
    }

    /// <summary>
    /// A character's moves. The move id is the index: the <see cref="CommonMove"/>s first, then the
    /// character's own moves.
    /// </summary>
    public struct MoveSetBlob
    {
        /// <summary>Moves by id.</summary>
        public BlobArray<MoveDef> Moves;

        public DuelRole RoleOf(int id) => (uint)id < (uint)Moves.Length ? Moves[id].Role : DuelRole.Standard;

        public short FindRole(DuelRole role)
        {
            for (short i = 0; i < Moves.Length; i++)
                if (Moves[i].Role == role) return i;
            return -1;
        }

        /// <summary>Id of the move with this name hash, or -1.</summary>
        public int IndexOf(uint nameHash)
        {
            for (var i = 0; i < Moves.Length; i++)
                if (Moves[i].NameHash == nameHash) return i;
            return -1;
        }
    }

    /// <summary>A fighter's move set.</summary>
    public struct MoveSet : IComponentData
    {
        /// <summary>The blob; owned by whoever built it.</summary>
        public BlobAssetReference<MoveSetBlob> Value;
    }
}
