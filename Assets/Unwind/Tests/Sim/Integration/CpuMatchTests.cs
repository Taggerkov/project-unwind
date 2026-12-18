using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// The Redeemer CPU in the full simulation, in slot two, against an idle or scripted player one and
    /// against itself. The CPU draws from the match's random state, so whether it guards or counters a
    /// given move depends on the seed. The seeds below were found by searching upward from 1000 for the
    /// first seed where the roll in question passes, or fails; each test checks the roll it relies on.
    /// Small seeds give the xorshift generator small first draws, so below a few hundred every seed passes
    /// its first rolls alike; the search starts above them.
    /// </summary>
    public class CpuMatchTests
    {
        /// <summary>Any seed: the tests that use it do not depend on a particular roll.</summary>
        const uint Seed = 1000;
        /// <summary>The guard roll for the first 5L passes.</summary>
        const uint GuardSeed = 1000;
        /// <summary>The guard roll for the first 5L fails.</summary>
        const uint NoGuardSeed = 12345;
        /// <summary>The roll for the first rekka passes.</summary>
        const uint RekkaCounterSeed = 1000;
        /// <summary>The roll for the first rekka fails.</summary>
        const uint NoRekkaCounterSeed = 12345;
        /// <summary>The roll for the first air dash passes.</summary>
        const uint AirDashCounterSeed = 1000;

        const int Startup = 6;
        /// <summary>Ticks between seeing a threat and acting on it, the first of them the tick it is seen.</summary>
        const int Reaction = 3;
        /// <summary>A match lasts at most three rounds of 99 seconds, plus frozen ticks and round changes.</summary>
        const int MatchTickLimit = 3 * 99 * 60 + 3000;

        RedeemerAssets _assets;
        BlobAssetReference<CpuBlob> _cpu;

        [OneTimeSetUp]
        public void Build()
        {
            _assets = new RedeemerAssets();
            _cpu = Redeemer.BuildCpu();
        }

        [OneTimeTearDown]
        public void Dispose()
        {
            _cpu.Dispose();
            _assets.Dispose();
        }

        /// <summary>A started match with the CPU in the given slots.</summary>
        ScriptedFight Fight(uint seed, params int[] cpuSlots)
        {
            var f = new ScriptedFight(new FullSim(_assets.Moves, _assets.Poses, seed));
            foreach (var slot in cpuSlots) CpuSetup.Attach(f.Sim, slot, _cpu);
            f.Sim.StartMatch();
            return f;
        }

        ref CpuBlob Cpu => ref _cpu.Value;

        int HintOf(short move) => Cpu.IndexOfMove(move);

        /// <summary>The CPU's state on the tick it first sees a threat: the roll is made, the reaction delay runs.</summary>
        static void AssertRoll(in CpuState seen, bool passed)
        {
            Assert.IsTrue(seen.ThreatActive, "a threat from the tick after the move starts");
            Assert.IsTrue(seen.GuardDecided, "the roll is made at once");
            Assert.AreEqual(passed, seen.GuardThisThreat, passed ? "and passed" : "and failed");
            Assert.AreEqual(Reaction - 1, seen.ReactionDelay);
        }

        static string Held(InputCommand command) => command.Direction == Direction.Neutral ? "5" : ((int)command.Direction).ToString();

        [Test]
        public void CpuLandsAttacksOnAnIdleOpponent()
        {
            using var f = Fight(Seed, 1);
            var start = f.Idle(1200);
            var hits = f.TicksWith("Hit p2 on p1", start, start + 1199);
            Assert.GreaterOrEqual(hits.Count, 3, "the CPU walks in and pokes");
            Assert.IsTrue(f.State.RoundsP2 > 0 || f.Get<Health>(0).Current < 500f);
        }

        [Test]
        public void CpuLandsAttacksOnAWalkingOpponent()
        {
            using var f = Fight(Seed, 1);
            var start = f.Play(string.Concat(Enumerable.Repeat("4*40 6*40 ", 15)));
            Assert.GreaterOrEqual(f.TicksWith("Hit p2 on p1", start, f.State.Tick).Count, 3);
        }

        [Test]
        public void CpuGuardsWhenItsGuardRollPasses()
        {
            using var f = Fight(GuardSeed, 1);
            var press = f.Play("5*15 5+L") + 15;
            f.Expect(press, Ev.Move(0, Redeemer.LightPunch));
            f.Play("5");
            AssertRoll(f.Get<CpuState>(1), passed: true);

            for (var after = 2; after <= Startup; after++)
            {
                f.Play("5");
                Assert.IsTrue(f.Get<MoveState>(1).CanBlock, $"{after} ticks after the press the CPU is free to block");
                if (after >= Reaction) Assert.AreEqual("6", Held(f.Get<InputCommand>(1)), $"{after} ticks after the press the CPU holds away, screen right");
            }
            f.Expect(press + Startup, Ev.Blocked(0, 1, HitLevel.One), Ev.Move(1, CommonMove.Blockstun));
            Assert.IsTrue(f.Get<CpuState>(1).CommittedToBlock);
            Assert.AreEqual(500f, f.Get<Health>(1).Current);
        }

        [Test]
        public void CpuIsHitWhenItsGuardRollFails()
        {
            using var f = Fight(NoGuardSeed, 1);
            var press = f.Play("5*15 5+L 5") + 15;
            f.Expect(press, Ev.Move(0, Redeemer.LightPunch));
            AssertRoll(f.Get<CpuState>(1), passed: false);
            f.Play("5*5");
            CollectionAssert.Contains(f.EventsAt(press + Startup), Ev.Hit(0, 1, HitLevel.One, false, 20, 480));
        }

        [Test]
        public void GuardOutcomeFollowsTheRollOverManySeeds()
        {
            // Start before either fighter enters attack range. The fixture's long punch spans both spawns.
            const string Punches = "5*15 5+L 5*79 5+L 5*79 5+L 5*79";
            int guarded = 0, struck = 0;
            for (var seed = Seed; seed < Seed + 30; seed++)
            {
                using var f = Fight(Seed + (seed - Seed) * 1291, 1);
                var start = f.State.Tick + 1;
                var rolls = new Dictionary<uint, (bool passed, bool neutral)>();
                foreach (var command in InputScript.Parse(Punches))
                {
                    f.Play(command.Buttons == Buttons.Light ? "5+L" : "5");
                    var tick = f.State.Tick;
                    foreach (var press in rolls.Keys.ToList())
                    {
                        var (passed, neutral) = rolls[press];
                        if (tick == press + 1) passed = f.Get<CpuState>(1).GuardThisThreat;
                        if (tick > press && tick < press + Startup) neutral &= f.Get<MoveState>(1).Phase == CombatPhase.Neutral
                            && f.Get<Body>(1).Grounded && !f.Get<Endurance>(1).Guarded;
                        rolls[press] = (passed, neutral);
                    }
                    if (f.EventsAt(tick).Contains(Ev.Move(0, Redeemer.LightPunch))) rolls[tick] = (false, true);
                }
                foreach (var (press, (passed, neutral)) in rolls)
                {
                    if (!neutral) continue;
                    var events = f.EventsAt(press + Startup);
                    if (passed)
                    {
                        CollectionAssert.Contains(events, Ev.Blocked(0, 1, HitLevel.One), $"seed {seed}, punch at {press - start}: roll passed");
                        guarded++;
                    }
                    else
                    {
                        Assert.IsTrue(events.Any(e => e.StartsWith("Hit p1 on p2", StringComparison.Ordinal)), $"seed {seed}, punch at {press - start}: roll failed");
                        struck++;
                    }
                }
            }
            Assert.Greater(guarded, 0);
            Assert.Greater(struck, 0);
        }

        /// <summary>
        /// Player one stands for 15 ticks, then plays <paramref name="move"/>, which starts <paramref name="moveId"/>
        /// on its tick <paramref name="startsAfter"/>; steps on to the tick the CPU sees it and returns the tick it started.
        /// </summary>
        static uint Threat(ScriptedFight f, string move, short moveId, int startsAfter)
        {
            var start = f.Play($"5*15 {move}");
            var threat = start + 15 + (uint)startsAfter;
            if (f.State.Tick < threat) f.Idle((int)(threat - f.State.Tick));
            f.Expect(threat, Ev.Move(0, moveId));
            f.Idle(1);
            return threat;
        }

        /// <summary>214L. The rekka needs a standing fighter, so it starts from the crouch-to-stand move a tick after the press.</summary>
        static uint Rekka(ScriptedFight f) => Threat(f, "2 1 4+L", Redeemer.Rekka1, 3);

        [Test]
        public void CpuBackDashesFromTheRekkaWhenItsRollPasses()
        {
            using var f = Fight(RekkaCounterSeed, 1);
            var threat = Rekka(f);
            AssertRoll(f.Get<CpuState>(1), passed: true);
            f.Idle(20);
            // Acted on once the reaction delay is over; the double tap of the back dash (screen right for the
            // CPU: two ticks, two neutral, one) starts the dash on its fifth tick.
            Assert.AreEqual(new List<uint> { threat + Reaction + 4 }, f.TicksWith(Ev.Move(1, Redeemer.BackDash), threat, threat + 20));
            CollectionAssert.IsEmpty(f.TicksWith("Hit p1 on p2", threat, threat + 20), "the rekka whiffs");
        }

        [Test]
        public void CpuDoesNotCounterTheRekkaWhenItsRollFails()
        {
            using var f = Fight(NoRekkaCounterSeed, 1);
            var threat = Rekka(f);
            AssertRoll(f.Get<CpuState>(1), passed: false);
            f.Idle(20);
            CollectionAssert.IsEmpty(f.TicksWith(Ev.Move(1, Redeemer.BackDash), threat, threat + 20));
        }

        [Test]
        public void CpuJumpsOverTheAirDashWhenItsRollPasses()
        {
            using var f = Fight(AirDashCounterSeed, 1);
            var threat = Threat(f, "8 5*8 6 5 6", Redeemer.AirForwardDash, 11);
            AssertRoll(f.Get<CpuState>(1), passed: true);
            f.Idle(10);
            Assert.AreEqual(new List<uint> { threat + Reaction }, f.TicksWith(Ev.Move(1, CommonMove.JumpPre), threat, threat + 10));
        }

        [Test]
        public void CpuRespectsItsCooldowns()
        {
            using var f = Fight(Seed, 1);
            var presses = new List<(uint tick, int round)>();
            // The same Light button also starts knee taps, aerial dives and all three rekkas.
            var starts = new List<(uint tick, int round)>();
            for (var i = 0; i < 12000; i++)
            {
                if (f.State.Phase == MatchPhase.Over) f.Sim.StartMatch();
                var tick = f.Idle(1);
                if ((f.Get<InputCommand>(1).Buttons & Buttons.Light) != 0) presses.Add((tick, f.State.Round));
                if (f.EventsAt(tick).Contains(Ev.Move(1, Redeemer.LightPunch))) starts.Add((tick, f.State.Round));
            }
            var cooldown = Cpu.Moves[HintOf(Redeemer.LightPunch)].CooldownTicks;
            Assert.GreaterOrEqual(starts.Count, 5);
            for (var i = 1; i < starts.Count; i++)
                if (starts[i].round == starts[i - 1].round)
                    Assert.GreaterOrEqual(starts[i].tick - starts[i - 1].tick, cooldown, $"presses at {starts[i - 1].tick} and {starts[i].tick}");
            foreach (var start in starts)
                Assert.IsTrue(presses.Any(p => p.tick <= start.tick && start.tick - p.tick <= MotionMatcher.ButtonLeniency), $"5L at {start} follows a press");
        }

        [Test]
        public void CpuStateResetsOnANewRound()
        {
            using var f = Fight(Seed, 1);
            var roundEnd = 0u;
            for (var i = 0; i < 2 * 99 * 60 && roundEnd == 0; i++)
            {
                var tick = f.Idle(1);
                if (f.EventsAt(tick).Any(e => e.StartsWith("RoundEnded", StringComparison.Ordinal))) roundEnd = tick;
            }
            Assert.AreNotEqual(0u, roundEnd, "round one ended");
            var before = f.Get<CpuState>(1);
            var cooldowns = f.Buffer<CpuCooldown>(1);
            Assert.AreEqual(1, before.Round);
            Assert.IsTrue(cooldowns.Any(c => c.Ticks > 0), "a cooldown was running when the round ended");

            var next = f.Idle(1);
            StringAssert.StartsWith(Ev.RoundStarted(2), f.EventsAt(next)[0]);
            Assert.AreEqual(1, f.Get<CpuState>(1).Round, "the CPU thinks before the round begins in the same step");
            f.Idle(1);
            var after = f.Get<CpuState>(1);
            Assert.AreEqual(2, after.Round);
            Assert.IsFalse(after.ThreatActive || after.GuardDecided || after.CommittedToBlock);
            Assert.AreEqual(-1, after.Defence);
            var reset = f.Buffer<CpuCooldown>(1);
            for (var i = 0; i < reset.Length; i++)
                Assert.IsTrue(reset[i].Ticks == 0 || reset[i].Ticks == Cpu.Moves[i].CooldownTicks, $"hint {i}: {reset[i].Ticks}");
        }

        /// <summary>Plays a CPU against CPU match to its end, returning the events of every tick.</summary>
        static List<string> PlayOut(ScriptedFight f, Invariants invariants)
        {
            var events = new List<string>();
            for (var i = 0; i < MatchTickLimit && f.State.Phase != MatchPhase.Over; i++)
            {
                var tick = f.Idle(1);
                invariants.Check();
                foreach (var e in f.EventsAt(tick)) events.Add($"{tick}: {e}");
            }
            return events;
        }

        [Test]
        public void CpuAgainstCpuEndsTheSameWayForTheSameSeedAndOtherwiseForAnother()
        {
            using var a = Fight(Seed, 0, 1);
            using var b = Fight(Seed, 0, 1);
            using var c = Fight(Seed + 1, 0, 1);
            var moveCount = _assets.Moves.Value.Moves.Length;
            var ea = PlayOut(a, new Invariants(a.Sim, moveCount));
            var eb = PlayOut(b, new Invariants(b.Sim, moveCount));
            var ec = PlayOut(c, new Invariants(c.Sim, moveCount));

            foreach (var f in new[] { a, b, c })
            {
                Assert.AreEqual(MatchPhase.Over, f.State.Phase, "the match was decided within the limit");
                Assert.IsTrue(f.EventsAt(f.State.Tick).Any(e => e.StartsWith("MatchEnded", StringComparison.Ordinal)));
            }
            Assert.IsTrue(ea.Any(e => e.Contains("Hit p1 on p2")) && ea.Any(e => e.Contains("Hit p2 on p1")), "both CPUs landed hits");
            CollectionAssert.AreEqual(ea, eb, "same seed, same match");
            var sa = WorldState.Read(a.Sim);
            var sb = WorldState.Read(b.Sim);
            for (var i = 0; i < sa.Count; i++) CollectionAssert.AreEqual(sa[i].Bytes, sb[i].Bytes, sa[i].Name);
            CollectionAssert.AreNotEqual(ea, ec, "another seed, another match");
        }
    }
}
