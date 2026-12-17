using NUnit.Framework;
using Unity.Mathematics;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Kinematics
{
    public class BodySpacingTests
    {
        static readonly float2 Low = new(-100, -100);
        static readonly float2 High = new(100, 100);

        [Test]
        public void WallsAreCentredOnTheMidpoint()
        {
            var walls = BodySpacing.Walls(SimFixtures.Stage(), 1);
            Assert.AreEqual(1 - StageDefaults.MaxSeparation / 2, walls.x, 1e-5f);
            Assert.AreEqual(1 + StageDefaults.MaxSeparation / 2, walls.y, 1e-5f);
        }

        [Test]
        public void WallsStayInsideTheStage()
        {
            var walls = BodySpacing.Walls(SimFixtures.Stage(), -19);
            Assert.AreEqual(-20f, walls.x);
            Assert.AreEqual(-20 + StageDefaults.MaxSeparation, walls.y, 1e-5f);
            walls = BodySpacing.Walls(SimFixtures.Stage(), 19);
            Assert.AreEqual(20f, walls.y, 1e-5f);

            var narrow = SimFixtures.Stage();
            narrow.MinX = -3;
            narrow.MaxX = 3;
            walls = BodySpacing.Walls(narrow, 2);
            Assert.AreEqual(new float2(-3, 3), walls);
        }

        [Test]
        public void LimitsKeepTheWholeBodyBetweenTheWalls()
        {
            Assert.AreEqual(new float2(-4.5f, 4.5f), BodySpacing.Limits(new float2(-5, 5), 0.5f));
        }

        [Test]
        public void CapsulesTouchByHeight()
        {
            var stats = SimFixtures.Stats();
            Assert.AreEqual(1f, BodySpacing.ContactDistance(0, stats, 0, stats), 1e-6f);
            Assert.AreEqual(1f, BodySpacing.ContactDistance(0, stats, 1, stats), 1e-6f);
            Assert.AreEqual(math.sqrt(0.75f), BodySpacing.ContactDistance(0, stats, 1.5f, stats), 1e-5f);
            Assert.AreEqual(0f, BodySpacing.ContactDistance(0, stats, 2, stats));
            Assert.AreEqual(0f, BodySpacing.ContactDistance(2.5f, stats, 0, stats));
        }

        [Test]
        public void ApartBodiesAreLeftAlone()
        {
            var end = new float2(0, 2);
            Assert.AreEqual(end, BodySpacing.Separate(new float2(0, 2), end, 1, Low, High));
        }

        [Test]
        public void BodiesThatDoNotTouchCrossFreely()
        {
            var end = new float2(0.1f, 0);
            Assert.AreEqual(end, BodySpacing.Separate(new float2(0, 0), end, 0, Low, High));
        }

        [Test]
        public void WalkerIntoStandingBodyIsBlocked()
        {
            var x = BodySpacing.Separate(new float2(0, 1), new float2(0.1f, 1), 1, Low, High);
            Assert.AreEqual(0f, x.x, 1e-6f);
            Assert.AreEqual(1f, x.y, 1e-6f);
        }

        [Test]
        public void BothWalkingInShareTheOverlapByTheirMotion()
        {
            var x = BodySpacing.Separate(new float2(0, 1), new float2(0.1f, 0.9f), 1, Low, High);
            Assert.AreEqual(0f, x.x, 1e-6f);
            Assert.AreEqual(1f, x.y, 1e-6f);
        }

        [Test]
        public void OverlapWithoutMotionIsSplitEvenly()
        {
            var x = BodySpacing.Separate(new float2(0, 0.5f), new float2(0, 0.5f), 1, Low, High);
            Assert.AreEqual(-0.25f, x.x, 1e-6f);
            Assert.AreEqual(0.75f, x.y, 1e-6f);
        }

        [Test]
        public void SidesComeFromTheStartOfTheStep()
        {
            var x = BodySpacing.Separate(new float2(3, 2), new float2(2.5f, 2), 1, Low, High);
            Assert.AreEqual(3f, x.x, 1e-6f, "slot 0 started on the right and stays there");
            Assert.AreEqual(2f, x.y, 1e-6f);
        }

        [Test]
        public void BodyAtTheWallPassesThePushOn()
        {
            var x = BodySpacing.Separate(new float2(-4.5f, -4f), new float2(-4.5f, -4f), 1, new float2(-4.5f, -4.5f), High);
            Assert.AreEqual(-4.5f, x.x, 1e-6f);
            Assert.AreEqual(-3.5f, x.y, 1e-6f);
        }
    }
}
