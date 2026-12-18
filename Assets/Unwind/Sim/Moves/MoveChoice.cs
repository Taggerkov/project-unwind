namespace Unwind.Sim
{
    /// <summary>A move picked to start, with the input that picked it.</summary>
    public struct MoveChoice
    {
        /// <summary>Id of the move, or -1 for none.</summary>
        public short MoveId;
        /// <summary>Specificity of the matched entry; -1 for none.</summary>
        public int Score;
        /// <summary>Buttons of the matched entry, watched by a negative edge.</summary>
        public Buttons EntryButtons;
        /// <summary>Direction of the matched entry's motion, watched by a negative edge.</summary>
        public Direction EntryDirection;

        /// <summary>No move.</summary>
        public static MoveChoice None => new MoveChoice { MoveId = -1, Score = -1 };

        /// <summary>A move started without input.</summary>
        public static MoveChoice Forced(short moveId) => new MoveChoice { MoveId = moveId, Score = -1 };

        /// <summary>True when a move was chosen.</summary>
        public readonly bool Found => MoveId >= 0;
    }

    /// <summary>The fighter's state that decides whether a move may be entered.</summary>
    public struct EntryGate
    {
        /// <summary>Current posture.</summary>
        public Posture Posture;
        /// <summary>Current combat phase.</summary>
        public CombatPhase Phase;
        /// <summary>True while an air action may still be used.</summary>
        public bool AirActionLeft;
        public int Stamina;
        public bool Guarded;

        /// <summary>The gate of a fighter.</summary>
        public static EntryGate Of(in MoveState state, in CharacterStats stats) => new EntryGate
        {
            Posture = state.Posture,
            Phase = state.Phase,
            Stamina = 100,
            AirActionLeft = state.AirActionsUsed < stats.MaxAirActions,
        };

        public static bool AllowsStance(DuelRole role, bool guarded) => role switch
        {
            DuelRole.GuardPress => guarded,
            DuelRole.OpenHook => !guarded,
            _ => true,
        };

        /// <summary>True when <paramref name="move"/> may be entered now.</summary>
        public readonly bool Admits(ref MoveDef move, bool allowFollowUp)
        {
            if (!AllowsStance(move.Role, Guarded)) return false;
            if (move.Role is DuelRole.Low or DuelRole.Trip or DuelRole.Grab && Posture == Posture.Airborne) return false;
            if (move.Cost > Stamina) return false;
            if (move.FollowUp && !allowFollowUp) return false;
            if (move.NeedsAirAction && !AirActionLeft) return false;
            if (move.Posture != Posture.Any && move.Posture != Posture) return false;
            var stunned = Phase is CombatPhase.Hitstun or CombatPhase.Blockstun;
            return move.StunGate switch
            {
                StunGate.NotStunned => !stunned,
                StunGate.StunnedOnly => stunned,
                StunGate.HitstunOnly => Phase == CombatPhase.Hitstun,
                StunGate.BlockstunOnly => Phase == CombatPhase.Blockstun,
                _ => true,
            };
        }
    }
}
