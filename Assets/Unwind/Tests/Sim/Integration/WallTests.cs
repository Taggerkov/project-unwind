using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// The stage edges, the separation limit and bodies pushing each other, driven by controller input:
    /// both fighters walked to each edge, walking, dashing and being knocked away up to the limit, a
    /// fighter in the corner and a jump at a cornered opponent. Every tick both bodies stay inside the
    /// stage and within the limit.
    /// </summary>
    public class WallTests
    {
        const float HalfWidth = 0.5f;
        /// <summary>Largest distance between the two centres: both bodies, edges included, fit between the walls.</summary>
        const float Limit = StageDefaults.MaxSeparation - 2 * HalfWidth;
        const float LeftmostX = StageDefaults.MinX + HalfWidth;
        const float RightmostX = StageDefaults.MaxX - HalfWidth;
        const float Contact = 2 * HalfWidth;

        /// <summary>A heavy on Heavy with the punch pose's reach and a knockback of 20 units per second.</summary>
        const short Shove = TestFighter.First;

        TestFighter _fighter;
        ScriptedFight _f;

        [OneTimeSetUp]
        public void Build() => _fighter = new TestFighter(set =>
            set.Move(Shove, "Shove", MoveCategory.Normal).Input(Motion.None, Buttons.Heavy).Punch(TestMoves.Hit(HitLevel.Three, 10, knockback: 20)));

        [OneTimeTearDown]
        public void Dispose() => _fighter.Dispose();

        [SetUp]
        public void SetUp()
        {
            _f = _fighter.Fight();
            _f.Sim.StartMatch();
            _f.Idle(1);
        }

        [TearDown]
        public void TearDown() => _f.Dispose();

        float X(int slot) => _f.Get<Body>(slot).Position.x;
        float Separation => Math.Abs(X(1) - X(0));

        /// <summary>Plays both scripts one tick at a time, checking the stage and the limit after every tick.</summary>
        void Play(string p1, string p2 = "")
        {
            var a = Ticks(p1);
            var b = Ticks(p2);
            for (var i = 0; i < Math.Max(a.Count, b.Count); i++)
            {
                var tick = _f.Play(i < a.Count ? a[i] : "5", i < b.Count ? b[i] : "5");
                for (var slot = 0; slot < 2; slot++)
                {
                    Assert.GreaterOrEqual(X(slot), LeftmostX - 1e-4f, $"tick {tick}: p{slot + 1} inside the left edge");
                    Assert.LessOrEqual(X(slot), RightmostX + 1e-4f, $"tick {tick}: p{slot + 1} inside the right edge");
                }
                Assert.LessOrEqual(Separation, Limit + 1e-4f, $"tick {tick}: within the separation limit");
            }
        }

        /// <summary>The tokens of an input script, one per tick.</summary>
        static List<string> Ticks(string script)
        {
            var ticks = new List<string>();
            foreach (var token in script.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var star = token.IndexOf('*');
                var count = star < 0 ? 1 : int.Parse(token[(star + 1)..]);
                for (var i = 0; i < count; i++) ticks.Add(star < 0 ? token : token[..star]);
            }
            return ticks;
        }

        [Test]
        public void BothWalkToTheLeftEdge()
        {
            Play("4*600", "4*600");
            Assert.AreEqual(LeftmostX, X(0), 1e-4f, "player one, walking back, stops at the edge");
            Assert.AreEqual(LeftmostX + Contact, X(1), 1e-4f, "player two, walking forward, stops at its body");
        }

        [Test]
        public void BothWalkToTheRightEdge()
        {
            Play("6*600", "6*600");
            Assert.AreEqual(RightmostX, X(1), 1e-4f);
            Assert.AreEqual(RightmostX - Contact, X(0), 1e-4f);
        }

        [Test]
        public void WalkingApartStopsAtTheLimitAroundTheMidpoint()
        {
            Play("4*300", "6*300");
            Assert.AreEqual(Limit, Separation, 1e-4f);
            Assert.AreEqual(0, X(0) + X(1), 1e-4f, "both gave way alike");
        }

        [Test]
        public void WalkingAwayFromAStandingOpponentStopsAtTheLimit()
        {
            Play("", "6*600");
            Assert.AreEqual(Limit, Separation, 1e-3f);
            Assert.AreEqual(-2.5f, X(0), 1e-4f, "the walls move with the midpoint and never push the one standing");
        }

        [Test]
        public void BackDashingAwayStopsAtTheLimit()
        {
            var dashes = 0;
            for (var i = 0; i < 8; i++)
            {
                var start = _f.State.Tick + 1;
                Play("4 5 4 5*40");
                dashes += _f.TicksWith(Ev.Move(0, Redeemer.BackDash), start, _f.State.Tick).Count;
            }
            Assert.AreEqual(8, dashes);
            Assert.AreEqual(Limit, Separation, 1e-3f);
            Assert.AreEqual(2.5f, X(1), 1e-4f);
        }

        [Test]
        public void KnockbackStopsAtTheLimit()
        {
            Play("", "6*70");
            var before = Separation;
            Assert.Less(before, 10, "inside the reach of the punch pose");
            var press = _f.Play("5+H");
            Play("5*6");
            _f.Expect(press + 6, Ev.Hit(0, 1, HitLevel.Three, false, 10, 490), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(20, _f.Get<Body>(1).FreeVelocity.x, 1e-4f);
            Play("5*60");
            Assert.Greater(before + 20f * 20f / (2 * Redeemer.Stats.GroundFriction), Limit, "the knockback alone would carry past the limit");
            Assert.AreEqual(Limit, Separation, 1e-3f);
        }

        [Test]
        public void KnockbackCarriesTheOpponentIntoTheCorner()
        {
            for (var i = 0; i < 6; i++)
            {
                var press = _f.Play("5+H");
                Play("5*40");
                Assert.AreEqual(Ev.Hit(0, 1, HitLevel.Three, false, 10, 490 - 10 * i), _f.EventsAt(press + 6)[0], $"shove {i + 1}");
                Play("6*60");
            }
            Assert.AreEqual(RightmostX, X(1), 1e-4f, "carried into the corner and held there");
            Assert.AreEqual(RightmostX - Contact, X(0), 1e-4f, "the attacker followed up to its body");
        }

        /// <summary>Player two backs into the right corner with player one walking after it; returns once both stand still there.</summary>
        void Cornered()
        {
            Play("6*600", "6*600");
            Assert.AreEqual(RightmostX, X(1), 1e-4f);
            Assert.AreEqual(RightmostX - Contact, X(0), 1e-4f);
        }

        [Test]
        public void CorneredFighterStaysInTheCornerWhenBlockingOrHit()
        {
            Cornered();
            var press = _f.Play("5+L 5*5", "6*6");
            var pushing = _f.Get<Body>(0).FreeVelocity.x;
            var block = _f.Play("5", "6");
            Assert.AreEqual(press + 6, block);
            _f.Expect(block, Ev.Blocked(0, 1, HitLevel.One), Ev.Move(1, CommonMove.Blockstun));
            // The walk into the cornered body leaves forward speed that friction is still taking away.
            Assert.AreEqual(pushing - 1.5f, _f.Get<Body>(0).FreeVelocity.x, 1e-4f, "the attacker's recoil");
            Play("5*30", "6*30");
            Assert.AreEqual(RightmostX, X(1), 1e-4f, "block knockback into the wall");
            Assert.LessOrEqual(X(0), RightmostX - Contact + 1e-4f);

            Play("6*60", "6*60");
            Assert.AreEqual(RightmostX - Contact, X(0), 1e-4f, "walking up to the cornered body");
            var hit = _f.Play("5+L 5*5");
            Play("5*30");
            _f.Expect(hit + 6, Ev.Hit(0, 1, HitLevel.One, false, 20, 480), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(RightmostX, X(1), 1e-4f, "hit knockback into the wall");
        }

        [Test]
        public void JumpAtACorneredOpponentLandsInFront()
        {
            Cornered();
            var jump = _f.Play("9");
            var highest = X(0);
            for (var i = 0; i < 200 && (i < 5 || !_f.Get<Body>(0).Grounded); i++)
            {
                Play("5");
                highest = Math.Max(highest, X(0));
            }
            Assert.IsTrue(_f.Get<Body>(0).Grounded);
            Assert.AreEqual(1, _f.TicksWith(Ev.Landed(0), jump, _f.State.Tick).Count);
            Assert.Greater(highest, RightmostX - Contact, "player one passed over the cornered body");
            Assert.AreEqual(RightmostX - Contact, X(0), 1e-4f, "and was pushed back in front of it on the way down");
            Assert.AreEqual(RightmostX, X(1), 1e-4f);
            Assert.AreEqual((sbyte)1, _f.Get<Body>(0).Facing);
            Assert.AreEqual((sbyte)-1, _f.Get<Body>(1).Facing);
        }
    }
}
