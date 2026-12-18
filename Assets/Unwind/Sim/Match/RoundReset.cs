using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>The state a fighter starts every round in.</summary>
    public static class RoundReset
    {
        /// <summary>Full health.</summary>
        public static Health Health(in CharacterStats stats) => new() { Current = stats.MaxHealth, Max = stats.MaxHealth };

        /// <summary>At rest on the ground at its spawn point, facing the other spawn point, with neutral overrides.</summary>
        public static Body Body(float spawnX, float opponentSpawnX, float groundY)
        {
            var body = new Body
            {
                Position = new float2(spawnX, groundY),
                Grounded = true,
                Facing = Facing.Toward(spawnX, opponentSpawnX),
            };
            body.ResetOverrides();
            return body;
        }

        /// <summary>No move, standing in neutral, free to turn.</summary>
        public static MoveState Move() => new()
        {
            MoveId = -1,
            LastMoveId = -1,
            Phase = CombatPhase.Neutral,
            Posture = Posture.Standing,
            Flags = MoveFlags.TurningEnabled,
        };

        /// <summary>The input history emptied; the ring keeps its position.</summary>
        public static InputCursor Cursor(InputCursor cursor)
        {
            cursor.Count = 0;
            return cursor;
        }
    }
}
