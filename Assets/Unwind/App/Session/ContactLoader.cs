using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.App
{
    internal static class ContactLoader
    {
        internal static BlobAssetReference<ContactSheet> Load(int moves)
        {
            using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Vespers/Contacts").bytes));
            if (reader.ReadInt32() != 1 || reader.ReadInt32() != moves * 2)
                throw new InvalidDataException("Redeemer contacts need rebaking.");

            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<ContactSheet>();
            var clips = builder.Allocate(ref root.Clips, moves * 2);
            var frames = new List<ContactFrame>();
            var boxes = new List<Box>();
            for (int i = 0; i < clips.Length; i++)
            {
                int length = reader.ReadInt32();
                if (length <= 0) throw new InvalidDataException("Empty contact clip.");
                clips[i] = new ContactClip { Start = frames.Count, Length = length, Loop = reader.ReadInt32() != 0 };
                for (int tick = 0; tick < length; tick++)
                {
                    var frame = new ContactFrame {
                        First = boxes.Count, Body = reader.ReadByte(), Shield = reader.ReadByte(), Strike = reader.ReadByte()
                    };
                    frames.Add(frame);
                    for (int j = 0; j < frame.Body + frame.Shield + frame.Strike; j++)
                        boxes.Add(new Box {
                            Min = new float2(reader.ReadSingle(), reader.ReadSingle()),
                            Max = new float2(reader.ReadSingle(), reader.ReadSingle())
                        });
                }
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Unexpected trailing contacts.");
            builder.Construct(ref root.Frames, frames.ToArray());
            builder.Construct(ref root.Boxes, boxes.ToArray());
            return builder.CreateBlobAssetReference<ContactSheet>(Allocator.Persistent);
        }
    }
}
