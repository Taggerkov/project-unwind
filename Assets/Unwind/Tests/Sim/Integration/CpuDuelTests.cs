using NUnit.Framework;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    public sealed class CpuDuelTests
    {
        RedeemerAssets _assets;
        BlobAssetReference<CpuBlob> _cpu;
        FullSim _fight;
        SimWorld Sim => _fight.Sim;

        [SetUp]
        public void SetUp()
        {
            _assets = new RedeemerAssets();
            _cpu = Redeemer.BuildCpu();
            _fight = new FullSim(_assets.Moves, _assets.Poses, 7731);
            CpuSetup.Attach(Sim, 1, _cpu);
            Sim.StartMatch();
            Sim.Step();
        }

        [TearDown]
        public void TearDown()
        {
            _fight.Dispose();
            _cpu.Dispose();
            _assets.Dispose();
        }

        [Test]
        public void CompletedMotionLeavesExecutionOnTheNextDecision()
        {
            var state = CpuState.Begin(Sim.State.Round);
            state.Phase = CpuPhase.ExecuteMotion;
            state.GlobalCooldown = 8;
            Sim.Set(Sim.Fighter(1), state);
            Sim.Step();
            Assert.AreEqual(CpuPhase.CoolDown, _fight.Get<CpuState>(1).Phase);
        }

        [Test]
        public void TiredCpuDropsGuardAndWaitsForAReserveBeforeSpendingAgain()
        {
            var fighter = Sim.Fighter(1);
            Sim.Set(fighter, new Endurance { Guarded = true, Reserve = 9 * 60 });
            Sim.Step();
            Assert.AreEqual(Redeemer.Shift, _fight.Get<MoveState>(1).MoveId);
            Assert.IsFalse(_fight.Get<Endurance>(1).Guarded);
            for (int tick = 0; tick < 300; tick++)
            {
                var before = _fight.Get<Endurance>(1).Reserve;
                Sim.Step();
                if (_fight.Get<Endurance>(1).Reserve >= before) continue;
                Assert.GreaterOrEqual(before, 52 * 60);
                return;
            }
            Assert.Fail("Did not re-engage after recovery");
        }

        [Test]
        public void PressurePromptsGuardButDoesNotToggleItEveryTick()
        {
            Sim.Set(Sim.Fighter(1), new HitSignals { TookHit = true });
            Sim.Step();
            Assert.AreEqual(Redeemer.Shift, _fight.Get<MoveState>(1).MoveId);
            Assert.IsTrue(_fight.Get<Endurance>(1).Guarded);
            for (int tick = 0; tick < 75; tick++)
            {
                Sim.Step();
                Assert.IsTrue(_fight.Get<Endurance>(1).Guarded);
            }
        }

        [Test]
        public void GuardHistoryBuildsFromVisibleBlocksThenDecaysAndResets()
        {
            var player = Sim.Fighter(0);
            Sim.Set(player, new Endurance { Guarded = true, Reserve = Endurance.Full });
            Sim.Step();
            Assert.AreEqual(1, _fight.Get<CpuState>(1).GuardHabit);
            Sim.Set(Sim.Fighter(1), new HitSignals { WasBlocked = true });
            Sim.Step();
            Assert.GreaterOrEqual(_fight.Get<CpuState>(1).GuardHabit, 48);
            Sim.Set(player, Endurance.Fresh);
            for (int i = 0; i < 16; i++) Sim.Step();
            Assert.Zero(_fight.Get<CpuState>(1).GuardHabit);
            Sim.Set(player, new Endurance { Guarded = true });
            Sim.Step();
            Assert.Greater(_fight.Get<CpuState>(1).GuardHabit, 0);
            Sim.StartMatch();
            Sim.Step();
            Sim.Step();
            Assert.Zero(_fight.Get<CpuState>(1).GuardHabit);
        }
    }
}
