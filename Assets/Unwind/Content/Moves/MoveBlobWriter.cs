using System.Collections.Generic;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>Writes one authored move into its <see cref="MoveDef"/> in a blob.</summary>
    static class MoveBlobWriter
    {
        /// <summary>Fills <paramref name="def"/> from <paramref name="move"/>.</summary>
        public static void Write(BlobBuilder builder, ref MoveDef def, MoveBuilder move)
        {
            builder.AllocateString(ref def.Name, move.Name);
            def.NameHash = MoveNames.Hash(move.Name);
            def.Role = move.Role;
            def.Cost = move.Cost;
            def.Swap = move.Swap;
            def.Category = move.Category;
            def.Commit = move.Commit;
            def.Posture = move.EntryPosture;
            def.StunGate = move.StunGate;
            def.FollowUp = move.IsFollowUp;
            def.NeedsAirAction = move.NeedsAirAction;
            var inputs = builder.Allocate(ref def.Inputs, move.Inputs.Count);
            for (var i = 0; i < move.Inputs.Count; i++) WriteEntry(builder, ref inputs[i], move.Inputs[i]);
            Fill(builder, ref def.Gatlings, move.Gatlings);
            Fill(builder, ref def.WhiffCancels, move.WhiffCancels);
            Fill(builder, ref def.Program, move.ResolvedProgram());
            Fill(builder, ref def.Hits, move.Hits);
        }

        static void WriteEntry(BlobBuilder builder, ref InputEntry entry, InputCondition[] conditions)
        {
            Fill(builder, ref entry.Conditions, conditions);
            foreach (var c in conditions)
            {
                entry.Score += MotionMatcher.Specificity(c.Motion, c.Buttons);
                if (entry.AnchorButtons == Buttons.None) entry.AnchorButtons = c.Buttons;
                if (entry.AnchorMotion == Motion.None && MotionMatcher.IsPositive(c.Motion)) entry.AnchorMotion = c.Motion;
            }
        }

        static void Fill<T>(BlobBuilder builder, ref BlobArray<T> array, IReadOnlyList<T> items) where T : unmanaged
        {
            var target = builder.Allocate(ref array, items.Count);
            for (var i = 0; i < items.Count; i++) target[i] = items[i];
        }
    }
}
