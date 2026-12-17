using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>
    /// Authors a character's move set: the scripts of the common moves, then the character's own moves
    /// in id order, and builds the <see cref="MoveSetBlob"/>. Load time only.
    /// </summary>
    public sealed class MoveSetBuilder
    {
        readonly List<MoveBuilder> _moves = new();

        /// <summary>A set with every common move defined but for its script.</summary>
        public MoveSetBuilder()
        {
            for (var slot = (CommonMove)0; slot < CommonMove.Count; slot++) _moves.Add(CommonSlots.Create(slot));
        }

        /// <summary>The common move in <paramref name="slot"/>, already defined but for its script.</summary>
        public MoveBuilder Common(CommonMove slot) => _moves[(int)slot];

        /// <summary>Adds the next character move. <paramref name="id"/> must be the next free id, so named id constants stay true.</summary>
        public MoveBuilder Move(short id, string name, MoveCategory category)
        {
            if (id != _moves.Count) throw new ArgumentException($"{name}: id {id} given, next id is {_moves.Count}");
            var move = new MoveBuilder(id, name, category);
            _moves.Add(move);
            return move;
        }

        /// <summary>Builds the blob. The caller owns it and disposes of it.</summary>
        public BlobAssetReference<MoveSetBlob> Build(Allocator allocator = Allocator.Persistent)
        {
            Validate();
            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<MoveSetBlob>();
            var moves = builder.Allocate(ref root.Moves, _moves.Count);
            for (var i = 0; i < _moves.Count; i++) MoveBlobWriter.Write(builder, ref moves[i], _moves[i]);
            return builder.CreateBlobAssetReference<MoveSetBlob>(allocator);
        }

        void Validate()
        {
            foreach (var move in _moves)
            {
                if (move.Program.Count == 0) throw new InvalidOperationException($"{move.Name}: no script");
                foreach (var target in move.Gatlings) CheckTarget(move, target);
                foreach (var target in move.WhiffCancels) CheckTarget(move, target);
            }
        }

        void CheckTarget(MoveBuilder move, short target)
        {
            if (target < 0 || target >= _moves.Count) throw new InvalidOperationException($"{move.Name}: cancel into unknown move {target}");
        }
    }
}
