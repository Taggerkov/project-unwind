using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// The state of a simulation world: every component and buffer of the match entity and both
    /// fighters, contract and moves module alike. Reads it as raw bytes for comparison and copies it into
    /// another world. Both worlds must share their blobs (<see cref="RedeemerAssets"/>), since a blob
    /// reference is copied and compared as the pointer it is; the entity a <see cref="Combatant"/> names
    /// as its opponent is mapped to the other world's fighter of the same slot.
    /// </summary>
    static class WorldState
    {
        /// <summary>A component or buffer of the state, and the bytes it held.</summary>
        public readonly struct Part
        {
            /// <summary>Entity label, type and, for a buffer, its length.</summary>
            public readonly string Name;
            /// <summary>The raw bytes.</summary>
            public readonly byte[] Bytes;

            /// <summary>A part with its name and bytes.</summary>
            public Part(string name, byte[] bytes)
            {
                Name = name;
                Bytes = bytes;
            }
        }

        /// <summary>Every part of the state, raw, in a fixed order.</summary>
        public static List<Part> Read(SimWorld sim)
        {
            var reader = new Reader(sim);
            ForEachEntity(sim, (entity, label) => reader.Visit(entity, label));
            return reader.Parts;
        }

        /// <summary>Overwrites the state of <paramref name="into"/> with that of <paramref name="from"/>.</summary>
        public static void Copy(SimWorld from, SimWorld into)
        {
            var copier = new Copier(from, into);
            copier.Visit(from.Match, into.Match);
            for (var slot = 0; slot < 2; slot++)
            {
                copier.Visit(from.Fighter(slot), into.Fighter(slot));
                var combatant = from.Get<Combatant>(from.Fighter(slot));
                combatant.Opponent = into.Fighter(1 - slot);
                into.Set(into.Fighter(slot), combatant);
            }
        }

        /// <summary>Component types on the entities of a world that the state does not cover (zero-sized tags aside).</summary>
        public static List<string> Uncovered(SimWorld sim)
        {
            var known = new KnownTypes();
            Visit(known);
            known.Types.Add(ComponentType.ReadWrite<Combatant>().TypeIndex);
            var missing = new List<string>();
            ForEachEntity(sim, (entity, label) =>
            {
                using var types = sim.Entities.GetComponentTypes(entity, Allocator.Temp);
                foreach (var type in types)
                    if (!TypeManager.GetTypeInfo(type.TypeIndex).IsZeroSized && !known.Types.Contains(type.TypeIndex))
                        missing.Add($"{label}: {type}");
            });
            return missing;
        }

        /// <summary>Raw bytes of a value, padding included.</summary>
        public static byte[] Bytes<T>(T value) where T : unmanaged
        {
            var one = new NativeArray<T>(1, Allocator.Temp);
            one[0] = value;
            var bytes = one.Reinterpret<byte>(UnsafeUtility.SizeOf<T>()).ToArray();
            one.Dispose();
            return bytes;
        }

        interface IVisitor
        {
            void Component<T>() where T : unmanaged, IComponentData;
            void Buffer<T>() where T : unmanaged, IBufferElementData;
        }

        /// <summary>Every component and buffer type of the state but <see cref="Combatant"/>, which holds an entity.</summary>
        static void Visit(IVisitor v)
        {
            v.Component<MatchConfig>();
            v.Component<MatchState>();
            v.Buffer<SimEvent>();
            v.Component<CharacterStats>();
            v.Component<Health>();
            v.Component<Body>();
            v.Component<MoveState>();
            v.Component<Endurance>();
            v.Component<CpuState>();
            v.Component<CpuProfile>();
            v.Buffer<CpuCooldown>();
            v.Component<ActiveHit>();
            v.Component<Stun>();
            v.Component<HitSignals>();
            v.Component<InputCommand>();
            v.Component<InputCursor>();
            v.Component<PoseBoxes>();
            v.Component<MoveSet>();
            v.Component<MoveRuntime>();
            v.Buffer<InputSample>();
            v.Buffer<Hurtbox>();
            v.Buffer<Hitbox>();
            v.Buffer<HitMemory>();
        }

        static void ForEachEntity(SimWorld sim, System.Action<Entity, string> action)
        {
            action(sim.Match, "match");
            action(sim.Fighter(0), "p1");
            action(sim.Fighter(1), "p2");
        }

        sealed class Reader : IVisitor
        {
            readonly SimWorld _sim;
            Entity _entity;
            string _label;
            public readonly List<Part> Parts = new();

            public Reader(SimWorld sim) => _sim = sim;

            public void Visit(Entity entity, string label)
            {
                _entity = entity;
                _label = label;
                WorldState.Visit(this);
                if (!_sim.Entities.HasComponent<Combatant>(entity)) return;
                var combatant = _sim.Get<Combatant>(entity);
                var opponentSlot = _sim.Get<Combatant>(combatant.Opponent).Slot;
                combatant.Opponent = Entity.Null;
                Parts.Add(new Part($"{label}.Combatant", Bytes(combatant)));
                Parts.Add(new Part($"{label}.Combatant.Opponent", new[] { opponentSlot }));
            }

            public void Component<T>() where T : unmanaged, IComponentData
            {
                if (_sim.Entities.HasComponent<T>(_entity))
                    Parts.Add(new Part($"{_label}.{typeof(T).Name}", Bytes(_sim.Entities.GetComponentData<T>(_entity))));
            }

            public void Buffer<T>() where T : unmanaged, IBufferElementData
            {
                if (!_sim.Entities.HasBuffer<T>(_entity)) return;
                var elements = _sim.Entities.GetBuffer<T>(_entity, true).AsNativeArray();
                Parts.Add(new Part($"{_label}.{typeof(T).Name}[{elements.Length}]", elements.Reinterpret<byte>(UnsafeUtility.SizeOf<T>()).ToArray()));
            }
        }

        sealed class Copier : IVisitor
        {
            readonly SimWorld _from;
            readonly SimWorld _into;
            Entity _source;
            Entity _target;

            public Copier(SimWorld from, SimWorld into)
            {
                _from = from;
                _into = into;
            }

            public void Visit(Entity source, Entity target)
            {
                _source = source;
                _target = target;
                WorldState.Visit(this);
            }

            public void Component<T>() where T : unmanaged, IComponentData
            {
                if (_from.Entities.HasComponent<T>(_source))
                    _into.Entities.SetComponentData(_target, _from.Entities.GetComponentData<T>(_source));
            }

            public void Buffer<T>() where T : unmanaged, IBufferElementData
            {
                if (_from.Entities.HasBuffer<T>(_source))
                    _into.Entities.GetBuffer<T>(_target).CopyFrom(_from.Entities.GetBuffer<T>(_source, true));
            }
        }

        sealed class KnownTypes : IVisitor
        {
            public readonly HashSet<TypeIndex> Types = new();

            public void Component<T>() where T : unmanaged, IComponentData => Types.Add(ComponentType.ReadWrite<T>().TypeIndex);

            public void Buffer<T>() where T : unmanaged, IBufferElementData => Types.Add(ComponentType.ReadWrite<T>().TypeIndex);
        }
    }
}
