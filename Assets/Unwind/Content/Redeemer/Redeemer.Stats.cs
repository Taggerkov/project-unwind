using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        /// <summary>The Redeemer's tunables; the body is the capsule of the character's collider (radius 0.5, height 2).</summary>
        public static CharacterStats Stats => new()
        {
            MaxHealth = 500,
            ForwardWalkSpeed = 4.5f,
            ForwardWalkAcceleration = 200,
            BackWalkSpeed = 3.5f,
            BackWalkAcceleration = 200,
            ForwardDashSpeed = 7.5f,
            ForwardDashInitialSpeed = 10,
            ForwardDashAcceleration = 200,
            BackDashSpeed = 4.5f,
            BackDashJump = 1.8f,
            AirForwardDashSpeed = 11,
            AirForwardDashDecay = 0.9f,
            AirForwardDashTicks = 12,
            AirForwardDashBurstTicks = 4,
            AirBackDashSpeed = 5,
            AirBackDashTicks = 10,
            JumpHeight = 6.5f,
            ForwardJumpDistance = 4.65f,
            BackJumpDistance = 3.5f,
            Gravity = 9.81f,
            GroundFriction = 35,
            AirFriction = 2,
            MaxAirActions = 1,
            BodyHalfWidth = 0.5f,
            BodyHeight = 2,
        };
    }
}
