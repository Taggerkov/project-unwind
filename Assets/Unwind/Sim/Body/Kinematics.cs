using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// Motion of one body over a flat ground line, in the order of a character controller step: ground
    /// contact first, then gravity and friction on the free velocity, then the move.
    /// </summary>
    public static class Kinematics
    {
        /// <summary>Height above the ground line within which a body counts as standing on it.</summary>
        public const float GroundTolerance = 0.005f;

        /// <summary>One full step of a body.</summary>
        public static Body Step(Body body, in CharacterStats stats, float groundY, float dt) =>
            Move(ApplyForces(Ground(body, groundY), stats, dt), groundY, dt);

        /// <summary>
        /// Ground contact at the start of the step: ignored while <see cref="Body.UngroundTicks"/> lasts (one
        /// tick is used up), found within <see cref="GroundTolerance"/> otherwise. Sets Landed and LeftGround.
        /// </summary>
        public static Body Ground(Body body, float groundY)
        {
            var wasGrounded = body.Grounded;
            bool grounded;
            if (body.UngroundTicks > 0)
            {
                grounded = false;
                body.UngroundTicks--;
            }
            else
            {
                grounded = body.Position.y <= groundY + GroundTolerance;
            }

            if (grounded) body.Position.y = groundY;
            body.Grounded = grounded;
            body.Landed = grounded && !wasGrounded;
            body.LeftGround = wasGrounded && !grounded;
            return body;
        }

        /// <summary>Gravity in the air, friction on the horizontal free velocity, and no downward free velocity on the ground.</summary>
        public static Body ApplyForces(Body body, in CharacterStats stats, float dt)
        {
            if (!body.IgnoreGravity && !body.Grounded)
                body.FreeVelocity.y -= stats.Gravity * body.GravityScale * dt;

            if (!body.IgnoreFriction)
            {
                var friction = (body.Grounded ? stats.GroundFriction : stats.AirFriction) * body.FrictionScale;
                body.FreeVelocity.x = Decelerate(body.FreeVelocity.x, friction * dt);
            }

            if (body.Grounded && body.FreeVelocity.y < 0) body.FreeVelocity.y = 0;
            return body;
        }

        /// <summary>A speed brought toward zero by <paramref name="amount"/>, stopping at zero.</summary>
        public static float Decelerate(float speed, float amount)
        {
            var reduced = math.abs(speed) - amount;
            return reduced <= 0 ? 0 : reduced * math.sign(speed);
        }

        /// <summary>World velocity of all channels: the local constant channel turned by facing, the world constant channel and the free channel.</summary>
        public static float2 Velocity(in Body body) =>
            new float2(body.ConstantVelocityLocal.x * body.Facing, body.ConstantVelocityLocal.y) + body.ConstantVelocityWorld + body.FreeVelocity;

        /// <summary>Moves by the velocity. A grounded body stays on the ground line; an airborne one stops on it.</summary>
        public static Body Move(Body body, float groundY, float dt)
        {
            var position = body.Position + Velocity(body) * dt;
            position.y = body.Grounded ? groundY : math.max(position.y, groundY);
            body.Position = position;
            return body;
        }

        /// <summary>The posture after a ground transition: standing on landing, airborne on leaving the ground.</summary>
        public static Posture PostureAfter(in Body body, Posture posture) =>
            body.Landed ? Posture.Standing : body.LeftGround ? Posture.Airborne : posture;
    }
}
