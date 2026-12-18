using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Sim;

namespace Unwind.Tests
{
    public sealed class CpuDuelPlayTests : GameFixture
    {
        static void Start(SimWorld sim, uint seed)
        {
            var match = sim.State;
            match.Rng = new Unity.Mathematics.Random(seed);
            sim.Set(sim.Match, match);
            sim.StartMatch();
            sim.Step();
        }

        [UnityTest]
        public IEnumerator LiveCpuUsesItsMoveSet()
        {
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            Game.Dev.SetControl(0, SlotControl.Cpu);
            Game.Dev.SetControl(1, SlotControl.Cpu);
            var sim = Game.Sim;
            var count = sim.Get<MoveSet>(sim.Fighter(0)).Value.Value.Moves.Length;
            var starts = new int[count];
            Start(sim, 7391);
            for (int tick = 0; tick < 36000; tick++)
            {
                if (sim.State.Phase == MatchPhase.Over) sim.StartMatch();
                sim.Step();
                foreach (var e in sim.Events)
                    if (e.Kind == SimEventKind.MoveStarted) starts[e.A]++;
                if (tick % 2000 == 0) yield return null;
            }
            Debug.Log("CPU move starts " + string.Join(", ", starts));
            for (int id = 0; id < count; id++)
                Assert.Greater(starts[id], 0, $"Never started move {id}");
            Game.Dev.AutoTick = true;
        }

        [UnityTest]
        public IEnumerator CpuPunishesPassiveGuardAtBothHeights()
        {
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            var sim = Game.Sim;
            for (int slot = 0; slot < 2; slot++)
            {
                Game.Dev.SetControl(slot, SlotControl.Cpu);
                Game.Dev.SetControl(1 - slot, SlotControl.Idle);
                foreach (bool low in new[] { false, true })
                {
                    Start(sim, 3201);
                    var defender = sim.Fighter(1 - slot);
                    var victim = Endurance.Fresh;
                    victim.Guarded = true;
                    sim.Set(defender, victim);
                    int throws = 0, mix = 0;
                    for (int tick = 0; tick < 1000 && sim.State.Round == 1; tick++)
                    {
                        sim.SetInput(1 - slot, low ? Direction.Down : Direction.Neutral, Buttons.None);
                        sim.Step();
                        foreach (var e in sim.Events)
                        {
                            if (e.Kind != SimEventKind.Hit || e.Slot != slot) continue;
                            var role = DuelRules.Role(sim.Entities, sim.Fighter(slot));
                            if (role == DuelRole.Toss) throws++;
                            if (low ? role == DuelRole.Overhead : role is DuelRole.Low or DuelRole.Trip) mix++;
                        }
                    }
                    Debug.Log($"CPU slot {slot} low {low} throws {throws} mix {mix} health {sim.Get<Health>(defender).Current}");
                    Assert.Greater(throws, 0);
                    Assert.Greater(mix, 0);
                }
            }
            Game.Dev.AutoTick = true;
        }
    }
}
