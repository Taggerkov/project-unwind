using System;

namespace Unwind.Sim
{
    /// <summary>Stick direction in numpad notation. In an <see cref="InputCommand"/> 6 is screen right; in an <see cref="InputView"/> 6 is forward.</summary>
    public enum Direction : byte
    {
        Neutral = 0, DownBack = 1, Down = 2, DownForward = 3, Back = 4,
        Forward = 6, UpBack = 7, Up = 8, UpForward = 9,
    }

    [Flags]
    public enum Buttons : byte
    {
        None = 0, Light = 1, Medium = 2, Heavy = 4, Unique = 8, Guard = 16, Ability = 32,
    }

    /// <summary>Motion inputs a move can ask for. Directions are character space.</summary>
    public enum Motion : byte
    {
        None,
        Held4, Held6, Held2, Held8,
        HeldAnyBack, HeldAnyForward, HeldAnyDown, HeldAnyUp,
        DisallowAnyBack, DisallowAnyForward, DisallowAnyDown, DisallowAnyUp,
        Charge46, Charge64, Charge28, Charge82,
        QuarterForward, QuarterBack,
        DragonPunch, ReverseDragonPunch,
        HalfForward, HalfBack,
        FullCircle,
        DoubleTap4, DoubleTap6, DoubleTap2, DoubleTap8,
    }

    public enum Posture : byte { Standing, Crouching, Airborne, Any }

    public enum CombatPhase : byte { Neutral, Startup, Active, Recovery, Hitstun, Blockstun }

    public enum JumpKind : byte { Neutral, Forward, Backward }

    public enum HitLevel : byte { One, Two, Three, Four, Five }

    /// <summary>How the X of a knockback vector maps to the world.</summary>
    public enum AttackDirection : byte
    {
        /// <summary>Follows the attacker's facing.</summary>
        Attacker,
        /// <summary>Follows the victim's facing.</summary>
        Victim,
        /// <summary>Points from the attacker to the victim.</summary>
        AttackerToVictim,
        /// <summary>Points from the victim to the attacker.</summary>
        VictimToAttacker,
    }

    public enum MatchPhase : byte
    {
        /// <summary>No match. Nothing but input recording runs.</summary>
        Idle,
        /// <summary>A match was requested; the next step begins round one.</summary>
        Starting,
        Fighting,
        /// <summary>The match is decided; state stays readable until the world is disposed.</summary>
        Over,
    }

    public enum RoundEndReason : byte { None, Knockout, Timeout }

    public enum ControllerKind : byte { None, Player, Cpu }
}
