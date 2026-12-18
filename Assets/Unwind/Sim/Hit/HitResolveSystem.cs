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
            var em = state.EntityManager;
            var attack = DuelRules.Role(em, attacker);
            var active = SystemAPI.GetComponent<ActiveHit>(attacker);
            if (attack == DuelRole.Toss && !active.Enabled)
            {
                // Both actors are committed during the eight ticks between clinch and release.
                if (DuelRules.Role(em, victim) == DuelRole.Caught &&
                    SystemAPI.GetComponent<MoveState>(attacker).Frame < 8 &&
                    (MoveFighters.LoadEnv(em, victim, 1).Input.Current.Pressed & Buttons.Ability) != 0)
                    DuelRules.Separate(em, attacker, victim, events);
                return;
            }
            if (!active.Enabled) return;
            var victimSlot = (byte)(1 - slot);
            var memory = SystemAPI.GetBuffer<HitMemory>(attacker);
            if (HitRules.AlreadyStruck(memory.AsNativeArray(), active.HitId, victimSlot)) return;

            var hitboxes = SystemAPI.GetBuffer<Hitbox>(attacker).Reinterpret<Box>().AsNativeArray();
            var hurtboxes = SystemAPI.GetBuffer<Hurtbox>(victim).Reinterpret<Box>().AsNativeArray();
            var defense = DuelRules.Role(em, victim);
            if (DuelRules.Protected(defense, SystemAPI.GetComponent<MoveState>(victim).Frame)) return;
            // A secured grip resolves as a pair even if the victim leans outside the hand on release.
            if (attack == DuelRole.Toss ? defense != DuelRole.Caught : !HitRules.Overlaps(hitboxes, hurtboxes)) return;
            memory.Add(new HitMemory { HitId = active.HitId, VictimSlot = victimSlot });

            var a = Load(ref state, attacker, slot);
            var v = Load(ref state, victim, victimSlot);
            var input = new InputView(SystemAPI.GetBuffer<InputSample>(victim).AsNativeArray(), SystemAPI.GetComponent<InputCursor>(victim), v.Body.Facing);
            if (attack == DuelRole.Grab)
            {
                if (!v.Body.Grounded || v.Move.Phase is CombatPhase.Hitstun or CombatPhase.Blockstun ||
                    Unity.Mathematics.math.abs(a.Body.Position.x - v.Body.Position.x) > 1.32f) return;
                if (defense == DuelRole.Grab && v.Move.Phase != CombatPhase.Recovery ||
                    (input.Current.Pressed & Buttons.Ability) != 0)
                    DuelRules.Separate(em, attacker, victim, events);
                else
                {
                    DuelRules.Force(em, attacker, DuelRole.Toss, events);
                    DuelRules.Force(em, victim, DuelRole.Caught, events);
                }
                return;
            }
            if (defense == DuelRole.Parry && v.Move.Phase == CombatPhase.Active)
            {
                DuelRules.Force(em, victim, DuelRole.Riposte, events);
                events.Add(new SimEvent { Kind = SimEventKind.Blocked, AttackMove = a.Move.MoveId, Parry = true, Slot = slot, Other = victimSlot });
                hitstop = MatchRules.ExtendHitstop(hitstop, 5);
                return;
            }
            var blocked = DuelRules.Blocks(v.Move, input.Current.Direction,
                SystemAPI.GetComponent<Endurance>(victim).Guarded, attack);
            var counter = false;
            if (!blocked && v.Move.Phase == CombatPhase.Startup && em.HasComponent<MoveSet>(victim))
            {
                ref var moves = ref MoveFighters.Set(em, victim).Moves;
                int id = v.Move.MoveId;
                counter = (uint)id < (uint)moves.Length && moves[id].Hits.Length > 0;
            }
            var impact = HitRules.Apply(active.Spec, blocked, ref a, ref v, ref hitstop);
            impact.AttackMove = a.Move.MoveId;
            impact.Counter = counter;
            impact.Throw = attack == DuelRole.Toss;
            events.Add(impact);
            var down = !blocked && v.Body.Grounded && attack is DuelRole.Trip or DuelRole.Toss;
            if (down) v.Stun = default;
            Store(ref state, attacker, a);
            Store(ref state, victim, v);
            if (down) DuelRules.Force(em, victim, DuelRole.Down, events);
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
