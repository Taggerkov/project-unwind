using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Data;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// The boxes of the Redeemer's pose sheet (RedeemerCombatantPoseSheet and its collections 0, 1, 2, 4,
    /// 50 and 55), copied as authored (local X depth, Y up, Z forward) and baked by <see cref="PoseBoxBaker"/>.
    /// Every damage and block level uses the same collection, as in the sheet. Poses the sheet lacks (the
    /// crouch transitions 301 and 302, the placeholder 999) fall back to the default pose.
    /// </summary>
    static class RedeemerPoses
    {
        /// <summary>The standing body, also the default pose.</summary>
        static readonly AuthoredBox Standing = Authored(new float3(-0.25f, 0, -0.35f), new float3(0.25f, 1.8f, 0.35f));
        static readonly AuthoredBox Crouching = Authored(new float3(-0.25f, 0, -0.35f), new float3(0.25f, 1, 0.35f));
        static readonly AuthoredBox PunchArm = Authored(new float3(-0.25f, 0.45382237f, 0.25870848f), new float3(0.25f, 1.2438651f, 1.3503959f));
        static readonly AuthoredBox PunchReach = Authored(new float3(-0.25f, 0.45000005f, 0.34999943f), new float3(0.25f, 1.25f, 9.813658f));
        static readonly AuthoredBox RekkaReach = Authored(new float3(-0.25f, 1.15f, 0.29999983f), new float3(0.25f, 1.65f, 2.5f));

        /// <summary>Bakes the sheet. The caller owns the blob.</summary>
        public static BlobAssetReference<PoseBoxBlob> Bake()
        {
            var ids = new List<uint>();
            var poses = new List<Pose>();
            void Add(uint id, Pose pose)
            {
                ids.Add(id);
                poses.Add(pose);
            }

            foreach (var id in new uint[] { 0, 1, 2, 100, 101, 200 }) Add(id, Body(Standing));
            foreach (var id in new uint[] { 400, 401, 402 }) Add(id, Body(Crouching));
            Add(102, new Pose { Hurtboxes = new[] { Standing, PunchArm }, Hitboxes = new[] { PunchReach } });
            Add(201, new Pose { Hurtboxes = new[] { Standing }, Hitboxes = new[] { RekkaReach } });
            for (var level = HitLevel.One; level <= HitLevel.Five; level++)
            for (uint index = 0; index < 2; index++)
            {
                Add(PoseIds.Damage(level, index), Body(Standing));
                Add(PoseIds.Block(level, index), Body(Standing));
            }
            return PoseBoxBaker.Bake(ids.ToArray(), poses.ToArray(), Allocator.Persistent, Body(Standing));
        }

        static Pose Body(AuthoredBox box) => new() { Hurtboxes = new[] { box }, Hitboxes = Array.Empty<AuthoredBox>() };

        static AuthoredBox Authored(float3 min, float3 max) => new() { Min = min, Max = max };
    }
}
