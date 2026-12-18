using System;
using Unity.Entities;
using JsonUtility = UnityEngine.JsonUtility;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>Immutable lookup and wire catalogue built once per distinct move set.</summary>
    sealed class MoveNameCache
    {
        [Serializable]
        internal struct Catalogue { public Entry[] moves; }

        [Serializable]
        internal struct Entry
        {
            public int id;
            public string name, role, posture, category, stance;
            public int cost;
            public bool follow_up, swap;
            public string[] inputs;
        }

        readonly Entry[] _entries;
        public readonly string Json;

        public MoveNameCache(BlobAssetReference<MoveSetBlob> set)
        {
            _entries = new Entry[set.IsCreated ? set.Value.Moves.Length : 0];
            for (int i = 0; i < _entries.Length; i++)
            {
                ref var move = ref set.Value.Moves[i];
                var inputs = new string[move.Inputs.Length];
                for (int j = 0; j < inputs.Length; j++)
                {
                    ref var conditions = ref move.Inputs[j].Conditions;
                    var parts = new string[conditions.Length];
                    for (int k = 0; k < parts.Length; k++)
                    {
                        var c = conditions[k];
                        parts[k] = c.Motion == Motion.None ? c.Buttons.ToString() :
                            c.Buttons == Buttons.None ? c.Motion.ToString() : $"{c.Motion}+{c.Buttons}";
                    }
                    inputs[j] = string.Join(" & ", parts);
                }
                _entries[i] = new Entry
                {
                    id = i, name = move.Name.ToString(), role = move.Role.ToString(),
                    posture = move.Posture.ToString(), category = move.Category.ToString(),
                    stance = !EntryGate.AllowsStance(move.Role, false) ? "guarded" :
                        !EntryGate.AllowsStance(move.Role, true) ? "unguarded" : "either",
                    cost = move.Cost, follow_up = move.FollowUp, swap = move.Swap, inputs = inputs,
                };
            }
            Json = JsonUtility.ToJson(new Catalogue { moves = _entries });
        }

        public static BlobAssetReference<MoveSetBlob> Set(SimWorld sim, int slot)
        {
            var fighter = sim.Fighter(slot);
            return sim.Entities.HasComponent<MoveSet>(fighter) ? sim.Get<MoveSet>(fighter).Value : default;
        }

        public string Of(int id) => id < 0 ? TelemetryText.NoMove :
            id < _entries.Length ? _entries[id].name : TelemetryText.Unknown;
    }
}
