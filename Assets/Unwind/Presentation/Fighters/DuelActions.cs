using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.Presentation
{
    /// <summary>Local bone samples baked from Blender at the combat tick rate. Root motion stays in ECS.</summary>
    internal sealed class DuelActions
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Sample
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
        }

        readonly Transform[] _targets;
        readonly ContactClip[] _clips;
        readonly byte[] _data;

        internal DuelActions(Transform root)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            _data = Resources.Load<TextAsset>("Vespers/Duels").bytes;
            using var reader = new BinaryReader(new MemoryStream(_data));
            if (reader.ReadInt32() != 1) throw new InvalidDataException("Unknown DuelActions format");
            _targets = new Transform[reader.ReadInt32()];
            _clips = new ContactClip[reader.ReadInt32()];
            for (int i = 0; i < _targets.Length; i++)
                _targets[i] = bones[reader.ReadString()];
            for (int i = 0; i < _clips.Length; i++)
            {
                int frames = reader.ReadInt32();
                bool loop = reader.ReadInt32() != 0;
                _clips[i] = new ContactClip { Start = (int)reader.BaseStream.Position, Length = frames, Loop = loop };
                reader.BaseStream.Position += frames * _targets.Length * 40;
            }
            if (reader.BaseStream.Position != _data.Length) throw new InvalidDataException("Incomplete duel samples");
        }

        internal void Apply(in MoveState move, bool guarded, int stunTicks)
        {
            var clip = _clips[ContactClip.Index(move.MoveId, guarded)];
            int frame = clip.Sample(move, stunTicks);
            var samples = MemoryMarshal.Cast<byte, Sample>(new System.ReadOnlySpan<byte>(
                _data, clip.Start + frame * _targets.Length * 40, _targets.Length * 40));
            for (int i = 0; i < _targets.Length; i++)
            {
                ref readonly var sample = ref samples[i];
                _targets[i].SetLocalPositionAndRotation(sample.Position, sample.Rotation);
                _targets[i].localScale = sample.Scale;
            }
        }
    }
}
