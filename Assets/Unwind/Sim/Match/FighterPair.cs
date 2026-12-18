using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>The two fighter entities, addressed by slot.</summary>
    public struct FighterPair
    {
        /// <summary>Player one.</summary>
        public Entity P1;

        /// <summary>Player two.</summary>
        public Entity P2;

        /// <summary>The fighter in a slot.</summary>
        public readonly Entity this[int slot] => slot == 0 ? P1 : P2;

        /// <summary>Records the fighter of a slot.</summary>
        public void Set(in Combatant combatant, Entity entity)
        {
            if (combatant.Slot == 0) P1 = entity;
            else P2 = entity;
        }
    }
}
