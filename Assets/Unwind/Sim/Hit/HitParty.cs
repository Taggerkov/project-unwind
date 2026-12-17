namespace Unwind.Sim
{
    /// <summary>The components of a fighter that a hit reads or changes.</summary>
    public struct HitParty
    {
        /// <summary>Fighter slot.</summary>
        public byte Slot;
        /// <summary>Position, facing and velocity.</summary>
        public Body Body;
        /// <summary>Health.</summary>
        public Health Health;
        /// <summary>Move state.</summary>
        public MoveState Move;
        /// <summary>Pending stun.</summary>
        public Stun Stun;
        /// <summary>Hit signals of this tick.</summary>
        public HitSignals Signals;
    }
}
