using System;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Data;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Sim.Tests.Data
{
    public class PoseBoxBakerTests
    {
        private BlobAssetReference<PoseBoxBlob> _blob;

        [TearDown]
        public void DisposeBlob()
        {
            if (_blob.IsCreated) _blob.Dispose();
        }

        private static AuthoredBox Authored(float3 min, float3 max) => new() { Min = min, Max = max };

        private static Pose PoseWith(AuthoredBox[] hurt, AuthoredBox[] hit) => new() { Hurtboxes = hurt, Hitboxes = hit };

        private ref PoseBoxBlob Bake(uint[] ids, Pose[] poses)
        {
            _blob = PoseBoxBaker.Bake(ids, poses, Allocator.Persistent);
            return ref _blob.Value;
        }

        [Test]
        public void ToFighterBox_TakesForwardFromLocalZAndUpFromLocalY()
        {
            var box = PoseBoxBaker.ToFighterBox(Authored(new float3(-0.25f, 0.45f, 0.35f), new float3(0.25f, 1.25f, 2f)));

            Assert.AreEqual(new float2(0.35f, 0.45f), box.Min);
            Assert.AreEqual(new float2(2f, 1.25f), box.Max);
        }

        [Test]
        public void ToFighterBox_OrdersInvertedCorners()
        {
            var box = PoseBoxBaker.ToFighterBox(Authored(new float3(0, 2, 1), new float3(0, 0, -1)));

            Assert.AreEqual(new float2(-1, 0), box.Min);
            Assert.AreEqual(new float2(1, 2), box.Max);
        }

        [Test]
        public void ToWorld_FacingLeftMirrorsForwardOnly()
        {
            var box = PoseBoxBaker.ToFighterBox(Authored(new float3(0, 0, 1), new float3(0, 2, 3)));

            var right = box.ToWorld(new float2(10, 0), 1);
            var left = box.ToWorld(new float2(10, 0), -1);

            Assert.AreEqual(new float2(11, 0), right.Min);
            Assert.AreEqual(new float2(13, 2), right.Max);
            Assert.AreEqual(new float2(7, 0), left.Min);
            Assert.AreEqual(new float2(9, 2), left.Max);
        }

        [Test]
        public void Bake_SortsPosesByIdAndKeepsTheirBoxes()
        {
            var a = Authored(new float3(0, 0, 0), new float3(0, 1, 1));
            var b = Authored(new float3(0, 0, 2), new float3(0, 1, 3));
            var c = Authored(new float3(0, 0, 4), new float3(0, 1, 5));
            ref var blob = ref Bake(
                new uint[] { 5000, 3, 101 },
                new[] { PoseWith(new[] { a }, null), PoseWith(new[] { b }, new[] { c }), PoseWith(new[] { a, b }, null) });

            Assert.AreEqual(new uint[] { 3, 101, 5000 }, blob.PoseIds.ToArray());

            var index = blob.IndexOf(3);
            Assert.AreEqual(1, blob.Hurt[index].y);
            Assert.AreEqual(PoseBoxBaker.ToFighterBox(b).Min, blob.Boxes[blob.Hurt[index].x].Min);
            Assert.AreEqual(1, blob.Hit[index].y);
            Assert.AreEqual(PoseBoxBaker.ToFighterBox(c).Max, blob.Boxes[blob.Hit[index].x].Max);

            index = blob.IndexOf(101);
            Assert.AreEqual(2, blob.Hurt[index].y);
            Assert.AreEqual(PoseBoxBaker.ToFighterBox(a).Min, blob.Boxes[blob.Hurt[index].x].Min);
            Assert.AreEqual(PoseBoxBaker.ToFighterBox(b).Min, blob.Boxes[blob.Hurt[index].x + 1].Min);
            Assert.AreEqual(0, blob.Hit[index].y);
        }

        [Test]
        public void Bake_RangesTileTheBoxArrayWithoutGaps()
        {
            var a = Authored(new float3(0, 0, 0), new float3(0, 1, 1));
            ref var blob = ref Bake(
                new uint[] { 2, 1, 0 },
                new[] { PoseWith(new[] { a, a }, new[] { a }), PoseWith(null, new[] { a }), PoseWith(new[] { a }, null) });

            var next = 0;
            for (var i = 0; i < blob.PoseIds.Length; i++)
            {
                Assert.AreEqual(next, blob.Hurt[i].x);
                next += blob.Hurt[i].y;
                Assert.AreEqual(next, blob.Hit[i].x);
                next += blob.Hit[i].y;
            }
            Assert.AreEqual(blob.Boxes.Length, next);
            Assert.AreEqual(5, next);
        }

        [Test]
        public void Bake_EmptyPoseHasEmptyRanges()
        {
            ref var blob = ref Bake(new uint[] { 7 }, new[] { new Pose() });

            Assert.AreEqual(0, blob.IndexOf(7));
            Assert.AreEqual(0, blob.Hurt[0].y);
            Assert.AreEqual(0, blob.Hit[0].y);
            Assert.AreEqual(0, blob.Boxes.Length);
        }

        [Test]
        public void Bake_NoPosesGivesAnEmptyBlob()
        {
            ref var blob = ref Bake(Array.Empty<uint>(), Array.Empty<Pose>());

            Assert.AreEqual(0, blob.PoseIds.Length);
            Assert.AreEqual(-1, blob.IndexOf(0));
        }

        [Test]
        public void IndexOf_MissingIdIsMinusOne()
        {
            ref var blob = ref Bake(new uint[] { 100, 200, 300 }, new Pose[3]);

            Assert.AreEqual(-1, blob.IndexOf(999));
            Assert.AreEqual(-1, blob.IndexOf(150));
            Assert.AreEqual(-1, blob.IndexOf(0));
            Assert.AreEqual(2, blob.IndexOf(300));
        }

        [Test]
        public void Bake_DefaultPoseServesMissingPoses()
        {
            var own = Authored(new float3(0, 0, 0), new float3(0, 1, 1));
            var standing = Authored(new float3(-0.25f, 0, -0.35f), new float3(0.25f, 1.8f, 0.35f));
            _blob = PoseBoxBaker.Bake(new uint[] { 3 }, new[] { PoseWith(new[] { own }, new[] { own }) },
                Allocator.Persistent, PoseWith(new[] { standing }, null));
            ref var blob = ref _blob.Value;

            var hurt = blob.HurtRange(999);
            Assert.AreEqual(1, hurt.y);
            Assert.AreEqual(PoseBoxBaker.ToFighterBox(standing).Max, blob.Boxes[hurt.x].Max);
            Assert.AreEqual(0, blob.HitRange(999).y);
            Assert.AreEqual(blob.Hurt[0], blob.HurtRange(3));
            Assert.AreEqual(blob.Hit[0], blob.HitRange(3));
        }

        [Test]
        public void Bake_WithoutDefaultPoseMissingPosesHaveNoBoxes()
        {
            ref var blob = ref Bake(new uint[] { 3 }, new[] { PoseWith(new[] { Authored(0, 1) }, null) });

            Assert.AreEqual(0, blob.HurtRange(999).y);
            Assert.AreEqual(0, blob.HitRange(999).y);
        }

        [Test]
        public void Bake_RejectsDuplicateIds()
        {
            Assert.Throws<ArgumentException>(() => PoseBoxBaker.Bake(new uint[] { 4, 4 }, new Pose[2], Allocator.Persistent));
        }

        [Test]
        public void Bake_RejectsMismatchedLengths()
        {
            Assert.Throws<ArgumentException>(() => PoseBoxBaker.Bake(new uint[] { 4 }, new Pose[2], Allocator.Persistent));
        }

        [Test]
        public void PoseIds_ReservedCollectionsFollowHitLevel()
        {
            Assert.AreEqual(5000u, PoseIds.Damage(HitLevel.One));
            Assert.AreEqual(5401u, PoseIds.Damage(HitLevel.Five, 1));
            Assert.AreEqual(5500u, PoseIds.Block(HitLevel.One));
            Assert.AreEqual(5902u, PoseIds.Block(HitLevel.Five, 2));
            Assert.IsTrue(PoseIds.IsReserved(50));
            Assert.IsTrue(PoseIds.IsReserved(59));
            Assert.IsFalse(PoseIds.IsReserved(49));
            Assert.IsFalse(PoseIds.IsReserved(60));
        }
    }
}
