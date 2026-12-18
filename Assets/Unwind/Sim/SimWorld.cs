using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// The simulation: one world holding a match entity and two fighters, stepped by hand at
    /// 60 Hz. Nothing in it knows about rendering, audio, devices or wall-clock time.
    /// </summary>
    public sealed class SimWorld : IDisposable
    {
        public World World { get; }
        public EntityManager Entities => World.EntityManager;
        public Entity Match { get; }

        readonly Entity[] _fighters = new Entity[2];
        readonly SimInputGroup _input;
        readonly SimBeginGroup _begin;
        readonly SimCombatGroup _combat;
        readonly SimMotionGroup _motion;

        /// <summary>A world with its entities and no systems. Tests add the systems they exercise.</summary>
        public SimWorld(in MatchConfig config, in CharacterStats statsP1, in CharacterStats statsP2)
        {
            World = new World("Unwind.Sim", WorldFlags.Simulation);
            _input = World.CreateSystemManaged<SimInputGroup>();
            _begin = World.CreateSystemManaged<SimBeginGroup>();
            _combat = World.CreateSystemManaged<SimCombatGroup>();
            _motion = World.CreateSystemManaged<SimMotionGroup>();

            Match = Entities.CreateEntity(typeof(MatchConfig), typeof(MatchState), typeof(SimEvent));
            Entities.SetComponentData(Match, config);
            Entities.SetComponentData(Match, new MatchState
            {
                LastRoundWinner = -1,
                MatchWinner = -1,
                Rng = new Unity.Mathematics.Random(math.max(1u, config.Seed)),
            });

            _fighters[0] = CreateFighter(0, statsP1, config.Stage.SpawnP1, 1);
            _fighters[1] = CreateFighter(1, statsP2, config.Stage.SpawnP2, -1);
            SetOpponent(0, 1);
            SetOpponent(1, 0);
        }

        public Entity Fighter(int slot) => _fighters[slot];

        /// <summary>Adds a system at the end of a group. Systems run in the order they were added.</summary>
        public SimWorld Add<TGroup, TSystem>() where TGroup : OrderedGroup where TSystem : unmanaged, ISystem
        {
            World.GetExistingSystemManaged<TGroup>().AddSystemToUpdateList(World.CreateSystem<TSystem>());
            return this;
        }

        /// <summary>Sets what a fighter's controller holds for the next step.</summary>
        public void SetInput(int slot, Direction direction, Buttons buttons) =>
            Entities.SetComponentData(_fighters[slot], new InputCommand { Direction = direction, Buttons = buttons });

        /// <summary>Asks for a match. The next step starts round one.</summary>
        public void StartMatch()
        {
            var state = Entities.GetComponentData<MatchState>(Match);
            state.Phase = MatchPhase.Starting;
            Entities.SetComponentData(Match, state);
        }

        /// <summary>Advances the simulation by one tick.</summary>
        public void Step()
        {
            _input.Update();
            _begin.Update();
            _combat.Update();
            _motion.Update();
        }

        public T Get<T>(Entity entity) where T : unmanaged, IComponentData => Entities.GetComponentData<T>(entity);
        public void Set<T>(Entity entity, in T value) where T : unmanaged, IComponentData => Entities.SetComponentData(entity, value);
        public MatchState State => Entities.GetComponentData<MatchState>(Match);
        public MatchConfig Config => Entities.GetComponentData<MatchConfig>(Match);

        /// <summary>Events of the last step. Valid until the next step or structural change.</summary>
        public DynamicBuffer<SimEvent> Events => Entities.GetBuffer<SimEvent>(Match, true);

        public void Dispose()
        {
            if (World.IsCreated) World.Dispose();
        }

        Entity CreateFighter(byte slot, in CharacterStats stats, float2 spawn, sbyte facing)
        {
            var entity = Entities.CreateEntity(
                typeof(Combatant), typeof(CharacterStats), typeof(Health), typeof(Body), typeof(MoveState),
                typeof(Endurance), typeof(ActiveHit), typeof(Stun), typeof(HitSignals), typeof(InputCommand), typeof(InputCursor),
                typeof(PoseBoxes), typeof(InputSample), typeof(Hurtbox), typeof(Hitbox), typeof(HitMemory));
            Entities.SetComponentData(entity, new Combatant { Slot = slot });
            Entities.SetComponentData(entity, stats);
            Entities.SetComponentData(entity, Endurance.Fresh);
            Entities.SetComponentData(entity, new Health { Current = stats.MaxHealth, Max = stats.MaxHealth });
            var body = new Body { Position = spawn, Facing = facing, Grounded = true };
            body.ResetOverrides();
            Entities.SetComponentData(entity, body);
            Entities.SetComponentData(entity, new MoveState
            {
                MoveId = -1,
                LastMoveId = -1,
                Flags = MoveFlags.TurningEnabled,
            });
            Entities.GetBuffer<InputSample>(entity).ResizeUninitialized(InputView.Capacity);
            var samples = Entities.GetBuffer<InputSample>(entity).AsNativeArray();
            for (var i = 0; i < samples.Length; i++) samples[i] = default;
            return entity;
        }

        void SetOpponent(int slot, int other)
        {
            var combatant = Entities.GetComponentData<Combatant>(_fighters[slot]);
            combatant.Opponent = _fighters[other];
            Entities.SetComponentData(_fighters[slot], combatant);
        }
    }
}
