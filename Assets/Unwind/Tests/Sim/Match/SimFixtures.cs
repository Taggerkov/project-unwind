using Unity.Mathematics;

namespace Unwind.Sim.Tests.Match
{
    /// <summary>Data shared by the match, body and hit tests.</summary>
    public static class SimFixtures
    {
        /// <summary>Spawn X of player one; player two spawns mirrored.</summary>
        public const float SpawnX = -2.5f;

        /// <summary>
        /// Redeemer's stats. Body size from the character capsule of the old prefab: radius 0.5, height 2,
        /// standing on its origin.
        /// </summary>
        public static CharacterStats Stats() => new()
        {
            MaxHealth = 500,
            ForwardWalkSpeed = 4.5f, ForwardWalkAcceleration = 200,
            BackWalkSpeed = 3.5f, BackWalkAcceleration = 200,
            JumpHeight = 6.5f, ForwardJumpDistance = 4.65f, BackJumpDistance = 3.5f,
            Gravity = 9.81f, GroundFriction = 35, AirFriction = 2,
            MaxAirActions = 1,
            BodyHalfWidth = 0.5f, BodyHeight = 2,
        };

        /// <summary>The default stage with its ground at zero.</summary>
        public static StageBounds Stage() => StageDefaults.Bounds(0, new float2(SpawnX, 0), new float2(-SpawnX, 0));

        /// <summary>A world with the default rules and no systems.</summary>
        public static SimWorld World() => new(MatchRules.DefaultConfig(Stage(), 1), Stats(), Stats());

        /// <summary>Puts the match in a fight with a full timer, without any system.</summary>
        public static void Fight(SimWorld world)
        {
            var state = world.State;
            state.Phase = MatchPhase.Fighting;
            state.Round = 1;
            state.TimerTicks = world.Config.RoundTicks;
            world.Set(world.Match, state);
        }

        /// <summary>Moves a fighter, keeping the rest of its body.</summary>
        public static void Place(SimWorld world, int slot, float2 position, sbyte facing)
        {
            var body = world.Get<Body>(world.Fighter(slot));
            body.Position = position;
            body.Facing = facing;
            world.Set(world.Fighter(slot), body);
        }
    }
}
