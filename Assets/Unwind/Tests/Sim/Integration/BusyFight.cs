namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// A busy fight for long runs: both players walk, punch, block, chain rekkas, jump, air dash, run and
    /// back dash, each on a loop of its own length so the two never fall into step. Screen space: player
    /// one starts on the left, so 6 is forward for it and back for player two.
    /// </summary>
    static class BusyFight
    {
        const string P1 =
            "6*40 5+L 5*11 5+L 5*11 5 2 1 4+L 5*7 2 1 4+L 5*7 2 1 4+L 5*30 " +
            "8 5*20 6 5 6 5*30 9 5*15 4 5 4 5*40 6 5 6*15 5*5 4 5 4 5*30 6*25 5+L 5*20";

        const string P2 =
            "5*25 6*20 5+L 5*20 4*30 5 2 3 6+L 5*40 7 5*30 6 5 6 5*25 4*20 5+L 5*15 8 5*40 4*15 5+L 5*12 5+L 5*30";

        /// <summary>The input of both players.</summary>
        public static InputLog Log() => new(P1, P2);
    }
}
