using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Stamina in sixtieths of a point. Only advances on unfrozen combat ticks.</summary>
    public struct Endurance : IComponentData
    {
        public const int Full = 6000;
        public int Reserve;
        public int Delay;
        public bool Guarded;

        public static Endurance Fresh => new() { Reserve = Full };

        public void Recover(CombatPhase phase)
        {
            if (Delay > 0) Delay--;
            else if (phase == CombatPhase.Neutral)
                Reserve = math.min(Full, Reserve + (Guarded ? 12 : 24));
        }

        public bool TryStart(int cost, bool swap)
        {
            if (Reserve < cost * 60) return false;
            Reserve -= cost * 60;
            if (cost > 0 || swap) Delay = 30;
            if (swap) Guarded = !Guarded;
            return true;
        }

        public readonly int HitFrames(int frames) => Guarded ? math.max(1, (frames * 3 + 2) / 4) : frames;
    }
}
