using System;
using System.Linq;
using System.Reflection;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// The Redeemer with test moves after its own, authored with the content builder, and the Redeemer's
    /// pose boxes: for rules its own moves do not reach. Its common and own moves are the content's, so
    /// standing, walking, jumping and stun run as in the game; test moves show poses of its sheet.
    /// </summary>
    sealed class TestFighter : IDisposable
    {
        /// <summary>Id of the first test move.</summary>
        public const short First = Redeemer.AirForwardDash + 1;

        /// <summary>The move set: common moves, the Redeemer's moves, then the test moves.</summary>
        public readonly BlobAssetReference<MoveSetBlob> Moves;

        /// <summary>The Redeemer's pose boxes.</summary>
        public readonly BlobAssetReference<PoseBoxBlob> Poses = RedeemerPoses.Bake();

        /// <summary>Builds the set; <paramref name="testMoves"/> adds moves from <see cref="First"/> on.</summary>
        public TestFighter(Action<MoveSetBuilder> testMoves)
        {
            var set = new MoveSetBuilder();
            Define(set, "DefineCommonMoves");
            Define(set, "DefineMoves");
            testMoves(set);
            Moves = set.Build();
        }

        /// <summary>A full simulation with this fighter in both slots, not started; the fight owns the world.</summary>
        public ScriptedFight Fight(uint seed = 1) => new(new FullSim(Moves, Poses, seed));

        /// <summary>Runs one of the Redeemer's definition steps, which the content keeps to itself.</summary>
        static void Define(MoveSetBuilder set, string step)
        {
            var method = typeof(Redeemer).GetMethod(step, BindingFlags.NonPublic | BindingFlags.Static)
                         ?? throw new MissingMethodException(nameof(Redeemer), step);
            method.Invoke(null, new object[] { set });
        }

        /// <summary>Disposes the blobs.</summary>
        public void Dispose()
        {
            Moves.Dispose();
            Poses.Dispose();
        }
    }

    /// <summary>Pieces of test moves.</summary>
    static class TestMoves
    {
        /// <summary>A grounded hit along the attacker-to-victim line with its own numbers.</summary>
        public static HitSpec Hit(HitLevel level, float damage, int hitstun = 12, int hitstop = 5, float knockback = 2.5f) => new()
        {
            Level = level,
            Damage = damage,
            Hitstun = hitstun,
            Blockstun = 6,
            HitstopOnHit = hitstop,
            HitstopOnBlock = 2,
            Direction = AttackDirection.AttackerToVictim,
            HitKnockback = new float2(knockback, 0),
            BlockKnockback = new float2(1, 0),
            BlockSelfKnockback = new float2(-1.5f, 0),
        };

        /// <summary>
        /// The script of 5AtkP with another hit: startup 6 (poses 100 and 101), three active ticks of the
        /// punch pose 102, whose hitbox reaches 9.8 units, and six of recovery.
        /// </summary>
        public static MoveBuilder Punch(this MoveBuilder move, in HitSpec hit) => move
            .Pose(100, 3).Pose(101, 3)
            .BeginActive().Hit(hit).Pose(102, 3).ClearHit()
            .BeginRecovery().Pose(101, 3).Pose(100, 3);

        /// <summary>An input script (see <see cref="InputScript"/>) for the other facing: left and right swapped.</summary>
        public static string Mirror(string script) =>
            string.Join(" ", script.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(token => MirrorDigit(token[0]) + token[1..]));

        static char MirrorDigit(char digit) => digit switch
        {
            '1' => '3', '3' => '1', '4' => '6', '6' => '4', '7' => '9', '9' => '7',
            _ => digit,
        };
    }
}
