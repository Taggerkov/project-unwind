using Unity.Mathematics;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>The Redeemer's hits.</summary>
    static class RedeemerHits
    {
        /// <summary>The light attack preset: level one, 20 damage, 9 hitstun.</summary>
        public static readonly HitSpec Light = new()
        {
            Level = HitLevel.One,
            Damage = 20,
            Hitstun = 9,
            Blockstun = 5,
            HitstopOnHit = 5,
            HitstopOnBlock = 2,
            Direction = AttackDirection.AttackerToVictim,
            HitKnockback = new float2(2.5f, 0),
            BlockKnockback = new float2(1, 0),
            BlockSelfKnockback = new float2(-1.5f, 0),
        };

        /// <summary>First and second rekka hits.</summary>
        public static readonly HitSpec Rekka = new()
        {
            Level = HitLevel.One,
            Damage = 40,
            Hitstun = 25,
            Blockstun = 8,
            HitstopOnHit = 5,
            Direction = AttackDirection.AttackerToVictim,
            HitKnockback = new float2(0.5f, 0),
            BlockKnockback = new float2(1, 0),
            BlockSelfKnockback = new float2(-3, 0),
        };

        /// <summary>Third rekka hit: a level five launcher with a long hitstop.</summary>
        public static readonly HitSpec RekkaLauncher = Rekka with
        {
            Level = HitLevel.Five,
            HitstopOnHit = 20,
            Launcher = true,
            HitKnockback = new float2(2, 7),
        };
    }
}
