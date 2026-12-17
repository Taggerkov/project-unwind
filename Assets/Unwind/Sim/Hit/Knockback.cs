using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>World knockback of a hit. Authored vectors have X forward; the attack direction says forward for whom.</summary>
    public static class Knockback
    {
        /// <summary>Sign of the victim's knockback X for an attack direction.</summary>
        public static sbyte DirectionSign(AttackDirection direction, sbyte attackerFacing, sbyte victimFacing, float attackerX, float victimX) =>
            direction switch
            {
                AttackDirection.Victim => victimFacing,
                AttackDirection.AttackerToVictim => victimX >= attackerX ? (sbyte)1 : (sbyte)-1,
                AttackDirection.VictimToAttacker => attackerX >= victimX ? (sbyte)1 : (sbyte)-1,
                _ => attackerFacing,
            };

        /// <summary>The victim's knockback, on hit or on block, with X along the attack direction.</summary>
        public static float2 Victim(in HitSpec spec, bool blocked, sbyte directionSign)
        {
            var raw = blocked ? spec.BlockKnockback : spec.HitKnockback;
            return new float2(raw.x * directionSign, raw.y);
        }

        /// <summary>The attacker's recoil, on hit or on block, with X along the attacker's facing.</summary>
        public static float2 Attacker(in HitSpec spec, bool blocked, sbyte attackerFacing)
        {
            var raw = blocked ? spec.BlockSelfKnockback : spec.HitSelfKnockback;
            return new float2(raw.x * attackerFacing, raw.y);
        }
    }
}
