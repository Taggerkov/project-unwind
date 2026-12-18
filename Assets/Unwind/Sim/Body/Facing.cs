namespace Unwind.Sim
{
    /// <summary>Which way a fighter faces.</summary>
    public static class Facing
    {
        /// <summary>Facing toward the opponent: right when the opponent stands strictly to the right, left otherwise.</summary>
        public static sbyte Toward(float selfX, float opponentX) => opponentX > selfX ? (sbyte)1 : (sbyte)-1;

        /// <summary>Turns toward the opponent when the move state allows turning; keeps the facing otherwise.</summary>
        public static sbyte Auto(in MoveState move, sbyte facing, float selfX, float opponentX) =>
            move.CanTurn ? Toward(selfX, opponentX) : facing;
    }
}
