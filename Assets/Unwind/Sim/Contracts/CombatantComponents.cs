using System;
using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Marks a fighter and links it to its opponent.</summary>
    public struct Combatant : IComponentData
    {
        /// <summary>0 for player one, 1 for player two.</summary>
        public byte Slot;
        public Entity Opponent;
        public ControllerKind Controller;
    }

    /// <summary>Per-character tunables. Never changes during a match.</summary>
    public struct CharacterStats : IComponentData
    {
        public float MaxHealth;
        public float ForwardWalkSpeed, ForwardWalkAcceleration;
        public float BackWalkSpeed, BackWalkAcceleration;
        public float ForwardDashSpeed, ForwardDashInitialSpeed, ForwardDashAcceleration;
        public float BackDashSpeed, BackDashJump;
        public float AirForwardDashSpeed, AirForwardDashDecay;
        public int AirForwardDashTicks, AirForwardDashBurstTicks;
        public float AirBackDashSpeed;
        public int AirBackDashTicks;
        public float JumpHeight, ForwardJumpDistance, BackJumpDistance;
        public float Gravity, GroundFriction, AirFriction;
        public int MaxAirActions;
        /// <summary>Half width and height of the body used for pushing and walls.</summary>
        public float BodyHalfWidth, BodyHeight;
    }

    public struct Health : IComponentData
    {
        public float Current;
        public float Max;
        public readonly float Fraction => Max > 0 ? math.saturate(Current / Max) : 0;
        public readonly bool Depleted => Current <= 0;
    }

    /// <summary>
    /// Position and velocity. Two velocity channels: a constant one set by moves and untouched by
    /// physics, and a free one under gravity and friction. Local X is forward (multiplied by Facing).
    /// </summary>
    public struct Body : IComponentData
    {
        public float2 Position;
        public float2 FreeVelocity;
        public float2 ConstantVelocityLocal;
        public float2 ConstantVelocityWorld;
        public float GravityScale;
        public float FrictionScale;
        public bool IgnoreGravity;
        public bool IgnoreFriction;
        public bool Grounded;
        /// <summary>+1 facing screen right, -1 facing screen left.</summary>
        public sbyte Facing;
        /// <summary>Ticks during which ground contact is ignored (a jump or a launcher just left the ground).</summary>
        public byte UngroundTicks;
        /// <summary>True for the tick in which the body touched down. Written by kinematics.</summary>
        public bool Landed;
        /// <summary>True for the tick in which the body left the ground. Written by kinematics.</summary>
        public bool LeftGround;

        /// <summary>The per-move overrides in their neutral setting; applied whenever a move ends.</summary>
        public void ResetOverrides()
        {
            GravityScale = 1;
            FrictionScale = 1;
            IgnoreGravity = false;
            IgnoreFriction = false;
        }
    }

    [Flags]
    public enum MoveFlags : byte
    {
        None = 0,
        KaraWindowOpen = 1,
        KaraOverridden = 2,
        Iasa = 4,
        TurningEnabled = 8,
        /// <summary>A hit of the running move connected (hit or blocked).</summary>
        HitConfirmed = 16,
    }

    /// <summary>
    /// What a fighter is doing, as far as any other system or a reader needs to know. The move
    /// interpreter keeps its own bookkeeping in a component of its own.
    /// </summary>
    public struct MoveState : IComponentData
    {
        /// <summary>Stable id of the running move within the character's move set; -1 for none.</summary>
        public int MoveId;
        public int LastMoveId;
        /// <summary>Ticks the running move has run.</summary>
        public int Frame;
        /// <summary>Global pose id (collection * 100 + pose) currently shown.</summary>
        public uint PoseId;
        /// <summary>Ticks left in the current pose.</summary>
        public int PoseTicksLeft;
        public CombatPhase Phase;
        public Posture Posture;
        public JumpKind Jump;
        public MoveFlags Flags;
        public byte AirActionsUsed;

        public readonly bool Has(MoveFlags flag) => (Flags & flag) != 0;
        public void Set(MoveFlags flag, bool on) => Flags = on ? Flags | flag : Flags & ~flag;
        public readonly bool CanTurn => Posture == Posture.Standing && Phase == CombatPhase.Neutral && Has(MoveFlags.TurningEnabled);
        public readonly bool CanBlock => Phase is CombatPhase.Neutral or CombatPhase.Blockstun;
    }

    /// <summary>Everything one hit does. Authored per move.</summary>
    public struct HitSpec
    {
        public HitLevel Level;
        public float Damage;
        public int Hitstun;
        public int Blockstun;
        public int HitstopOnHit;
        public int HitstopOnBlock;
        public AttackDirection Direction;
        public bool Launcher;
        public float2 HitKnockback;
        public float2 HitSelfKnockback;
        public float2 BlockKnockback;
        public float2 BlockSelfKnockback;
        public bool OverridePose;
        public uint PoseOverride;
    }

    /// <summary>The hit the running move is offering this tick. Hitboxes only count while Enabled and Phase is Active.</summary>
    public struct ActiveHit : IComponentData
    {
        public bool Enabled;
        /// <summary>Distinguishes the hits of one move; a victim is struck once per id.</summary>
        public uint HitId;
        public HitSpec Spec;
    }

    /// <summary>Stun waiting to be turned into a hitstun or blockstun move, and its remaining length for readers.</summary>
    public struct Stun : IComponentData
    {
        public bool PendingHit;
        public bool PendingBlock;
        public int Ticks;
        /// <summary>Ticks of stun left, counted down while stunned; 0 otherwise.</summary>
        public int TicksLeft;
        public HitLevel Level;
        public bool OverridePose;
        public uint PoseOverride;
    }

    /// <summary>What happened to a fighter in the hit phase of this tick. Cleared at the start of each step.</summary>
    public struct HitSignals : IComponentData
    {
        public bool DealtHit;
        public bool WasBlocked;
        public bool TookHit;
        public bool BlockedHit;
        /// <summary>Health actually removed from this fighter this tick.</summary>
        public float DamageTaken;
    }
}
