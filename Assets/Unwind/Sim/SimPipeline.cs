namespace Unwind.Sim
{
    /// <summary>The systems of a full simulation step, in the order they run.</summary>
    public static class SimPipeline
    {
        /// <summary>Adds every system to its group. Call once, on a world that has none yet.</summary>
        public static SimWorld AddAll(SimWorld sim) => sim
            .Add<SimInputGroup, CpuThinkSystem>()
            .Add<SimInputGroup, InputRecordSystem>()
            .Add<SimBeginGroup, MatchBeginSystem>()
            .Add<SimCombatGroup, FacingSystem>()
            .Add<SimCombatGroup, MoveAdvanceSystem>()
            .Add<SimCombatGroup, MoveSelectSystem>()
            .Add<SimCombatGroup, BoxBuildSystem>()
            .Add<SimCombatGroup, HitResolveSystem>()
            .Add<SimCombatGroup, HitReactSystem>()
            .Add<SimCombatGroup, KnockoutSystem>()
            .Add<SimMotionGroup, KinematicsSystem>()
            .Add<SimMotionGroup, LandingSystem>()
            .Add<SimMotionGroup, RoundTimerSystem>();
    }
}
