using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Whether a hit connects, whether it is blocked, and what it does to both fighters.</summary>
    public static class HitRules
    {
        /// <summary>Whether any hitbox overlaps any hurtbox.</summary>
        public static bool Overlaps(NativeArray<Box> hitboxes, NativeArray<Box> hurtboxes)
        {
            foreach (var hitbox in hitboxes)
                foreach (var hurtbox in hurtboxes)
                    if (hitbox.Overlaps(hurtbox)) return true;
            return false;
        }

        /// <summary>Whether a hit of the running move already struck a victim.</summary>
        public static bool AlreadyStruck(NativeArray<HitMemory> memory, uint hitId, byte victimSlot)
        {
            foreach (var entry in memory)
                if (entry.HitId == hitId && entry.VictimSlot == victimSlot) return true;
            return false;
        }

        /// <summary>A victim blocks when it can block and holds back (4, 1 or 7) in character space.</summary>
        public static bool Blocks(in MoveState victim, Direction held) => victim.CanBlock && Directions.IsBack(held);

        /// <summary>Health after damage, never below zero; <paramref name="dealt"/> is the health actually removed.</summary>
        public static Health Damage(Health health, float amount, out float dealt)
        {
            var after = math.max(0, health.Current - amount);
            dealt = health.Current - after;
            health.Current = after;
            return health;
        }

        /// <summary>Hitstun waiting to start, with the hit's level and damage pose override.</summary>
        public static Stun HitStun(Stun stun, in HitSpec spec)
        {
            stun.PendingHit = true;
            stun.PendingBlock = false;
            stun.Ticks = spec.Hitstun;
            stun.Level = spec.Level;
            stun.OverridePose = spec.OverridePose;
            stun.PoseOverride = spec.PoseOverride;
            return stun;
        }

        /// <summary>Blockstun waiting to start, with the hit's level.</summary>
        public static Stun BlockStun(Stun stun, in HitSpec spec)
        {
            stun.PendingHit = false;
            stun.PendingBlock = true;
            stun.Ticks = spec.Blockstun;
            stun.Level = spec.Level;
            stun.OverridePose = false;
            stun.PoseOverride = 0;
            return stun;
        }

        /// <summary>
        /// Applies a connecting hit to both fighters: damage, stun, knockback and launch for the victim,
        /// recoil and the hit confirmation for the attacker, the signals of both and the hitstop. Returns
        /// the Hit or Blocked event.
        /// </summary>
        public static SimEvent Apply(in HitSpec spec, bool blocked, ref HitParty attacker, ref HitParty victim, ref int hitstop)
        {
            var sign = Knockback.DirectionSign(spec.Direction, attacker.Body.Facing, victim.Body.Facing, attacker.Body.Position.x, victim.Body.Position.x);
            victim.Body.FreeVelocity += Knockback.Victim(spec, blocked, sign);
            attacker.Body.FreeVelocity += Knockback.Attacker(spec, blocked, attacker.Body.Facing);
            attacker.Move.Set(MoveFlags.HitConfirmed, true);

            var hit = new SimEvent { Slot = attacker.Slot, Other = victim.Slot, A = (int)spec.Level };
            if (blocked)
            {
                victim.Stun = BlockStun(victim.Stun, spec);
                victim.Signals.BlockedHit = true;
                attacker.Signals.WasBlocked = true;
                hitstop = MatchRules.ExtendHitstop(hitstop, spec.HitstopOnBlock);
                hit.Kind = SimEventKind.Blocked;
                return hit;
            }

            victim.Health = Damage(victim.Health, spec.Damage, out var dealt);
            victim.Stun = HitStun(victim.Stun, spec);
            if (spec.Launcher) victim.Body.UngroundTicks = (byte)math.max(1, (int)victim.Body.UngroundTicks);
            victim.Signals.TookHit = true;
            victim.Signals.DamageTaken += dealt;
            attacker.Signals.DealtHit = true;
            hitstop = MatchRules.ExtendHitstop(hitstop, spec.HitstopOnHit);
            hit.Kind = SimEventKind.Hit;
            hit.B = spec.Launcher ? 1 : 0;
            hit.X = dealt;
            hit.Y = victim.Health.Current;
            return hit;
        }
    }
}
