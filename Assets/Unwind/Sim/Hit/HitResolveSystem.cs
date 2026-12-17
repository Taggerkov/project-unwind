using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>
    /// Resolves the hits of this tick, player one's first: overlap of the attacker's hitboxes with the
    /// victim's hurtboxes, once per hit and victim, then block or hit with all their effects.
    /// </summary>
    [BurstCompile]
    public partial struct HitResolveSystem : ISystem
    {
        /// <summary>Runs only with a match.</summary>
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        /// <summary>Resolves both fighters' hits.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var fighters = new FighterPair();
            foreach (var (combatant, entity) in SystemAPI.Query<RefRO<Combatant>>().WithEntityAccess())
                fighters.Set(combatant.ValueRO, entity);

            var match = SystemAPI.GetSingleton<MatchState>();
            var events = SystemAPI.GetSingletonBuffer<SimEvent>();
            for (var slot = 0; slot < 2; slot++)
                Resolve(ref state, fighters[slot], fighters[1 - slot], (byte)slot, ref match.HitstopTicks, events);
            SystemAPI.SetSingleton(match);
        }

        void Resolve(ref SystemState state, Entity attacker, Entity victim, byte slot, ref int hitstop, DynamicBuffer<SimEvent> events)
        {
            var active = SystemAPI.GetComponent<ActiveHit>(attacker);
            var victimSlot = (byte)(1 - slot);
            var memory = SystemAPI.GetBuffer<HitMemory>(attacker);
            if (HitRules.AlreadyStruck(memory.AsNativeArray(), active.HitId, victimSlot)) return;

            var hitboxes = SystemAPI.GetBuffer<Hitbox>(attacker).Reinterpret<Box>().AsNativeArray();
            var hurtboxes = SystemAPI.GetBuffer<Hurtbox>(victim).Reinterpret<Box>().AsNativeArray();
            if (!HitRules.Overlaps(hitboxes, hurtboxes)) return;
            memory.Add(new HitMemory { HitId = active.HitId, VictimSlot = victimSlot });

            var a = Load(ref state, attacker, slot);
            var v = Load(ref state, victim, victimSlot);
            var input = new InputView(SystemAPI.GetBuffer<InputSample>(victim).AsNativeArray(), SystemAPI.GetComponent<InputCursor>(victim), v.Body.Facing);
            var blocked = HitRules.Blocks(v.Move, input.Current.Direction);
            events.Add(HitRules.Apply(active.Spec, blocked, ref a, ref v, ref hitstop));
            Store(ref state, attacker, a);
            Store(ref state, victim, v);
        }

        HitParty Load(ref SystemState state, Entity fighter, byte slot) => new()
        {
            Slot = slot,
            Body = SystemAPI.GetComponent<Body>(fighter),
            Health = SystemAPI.GetComponent<Health>(fighter),
            Move = SystemAPI.GetComponent<MoveState>(fighter),
            Stun = SystemAPI.GetComponent<Stun>(fighter),
            Signals = SystemAPI.GetComponent<HitSignals>(fighter),
        };

        void Store(ref SystemState state, Entity fighter, in HitParty party)
        {
            SystemAPI.SetComponent(fighter, party.Body);
            SystemAPI.SetComponent(fighter, party.Health);
            SystemAPI.SetComponent(fighter, party.Move);
            SystemAPI.SetComponent(fighter, party.Stun);
            SystemAPI.SetComponent(fighter, party.Signals);
        }
    }
}
