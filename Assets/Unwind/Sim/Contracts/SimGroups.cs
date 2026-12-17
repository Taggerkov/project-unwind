using Unity.Entities;

[assembly: DisableAutoCreation]

namespace Unwind.Sim
{
    /// <summary>A group that keeps the order in which systems were added.</summary>
    public abstract partial class OrderedGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            EnableSystemSorting = false;
        }

        protected bool TryGetMatch(out MatchState match) => SystemAPI.TryGetSingleton(out match);
    }

    /// <summary>Runs every step, whatever the match is doing: CPU decisions, then input recording.</summary>
    public partial class SimInputGroup : OrderedGroup
    {
    }

    /// <summary>Runs every step: tick count, event clearing, match and round start, hitstop countdown.</summary>
    public partial class SimBeginGroup : OrderedGroup
    {
    }

    /// <summary>Moves, boxes, hits and knockouts. Skipped outside a fight and while hitstop that began on an earlier tick lasts.</summary>
    public partial class SimCombatGroup : OrderedGroup
    {
        protected override void OnUpdate()
        {
            if (TryGetMatch(out var match) && match.Phase == MatchPhase.Fighting && !match.Frozen)
                base.OnUpdate();
        }
    }

    /// <summary>Kinematics, landing and the round timer. Skipped like combat, and also on the tick a hitstop begins.</summary>
    public partial class SimMotionGroup : OrderedGroup
    {
        protected override void OnUpdate()
        {
            if (TryGetMatch(out var match) && match.Phase == MatchPhase.Fighting && match.HitstopTicks == 0 && !match.Frozen)
                base.OnUpdate();
        }
    }
}
