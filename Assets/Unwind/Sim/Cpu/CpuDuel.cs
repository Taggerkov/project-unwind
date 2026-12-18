using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Decisions for a mirror duel. Only completed simulation ticks are visible.
    /// All actions go through the ordinary input ring, including throw breaks and cancels.</summary>
    internal static class CpuDuel
    {
        public static InputCommand Step(ref CpuState state, NativeArray<CpuCooldown> timers,
            in CpuObservation seen, ref CpuBlob profile, ref Random rng, ref MoveSetBlob moves,
            in MoveState self, in MoveState rival, in Body body, in Body opponent,
            in Endurance meter, in Endurance enemy, in HitSignals signals, bool frozen)
        {
            if (!seen.Fighting)
            {
                state.Round = 0;
                return default;
            }

            CpuPerception.Observe(ref state, timers, seen, ref profile);
            if (signals.WasBlocked && enemy.Guarded) state.GuardHabit = math.min(180, state.GuardHabit + 55);
            if (signals.TookHit || signals.BlockedHit) state.Pressure = math.min(180, state.Pressure + 85);
            if (frozen) return state.Held;

            // The final direction belongs to ExecuteMotion. Retire that phase on the next decision
            // even when an attack or a knockdown keeps us out of the neutral branch.
            if (state.Phase == CpuPhase.ExecuteMotion && !state.Motion.Playing)
                state.Phase = CpuPhase.CoolDown;
            CpuPerception.TickCooldowns(ref state, timers);
            if (state.MobilityDelay > 0) state.MobilityDelay--;
            if (state.Pressure > 0) state.Pressure--;
            bool passive = enemy.Guarded && rival.CanBlock && rival.Posture != Posture.Airborne;
            state.GuardHabit = math.clamp(state.GuardHabit + (passive ? 1 : enemy.Guarded ? -1 : -4), 0, 180);
            if (self.MoveId != state.LastMove || self.Frame < state.LastFrame) state.TriedCancel = false;
            state.LastMove = self.MoveId;
            state.LastFrame = self.Frame;
            int stamina = meter.Reserve / 60;
            state.Saving = stamina < (state.Saving ? 52 : 23);

            state.Held = Choose(ref state, timers, seen, ref profile, ref rng, ref moves, self, rival,
                body, opponent, stamina, meter.Guarded, passive);
            return state.Held;
        }

        static InputCommand Choose(ref CpuState s, NativeArray<CpuCooldown> timers, in CpuObservation seen,
            ref CpuBlob cpu, ref Random rng, ref MoveSetBlob moves, in MoveState self, in MoveState rival,
            in Body body, in Body opponent, int stamina, bool guarded, bool passive)
        {
            var role = moves.RoleOf(self.MoveId);
            var target = moves.RoleOf(rival.MoveId);
            float distance = seen.Distance;
            if (seen.Stunned) return CpuDecision.WhileStunned(ref s, seen);
            if (role is DuelRole.Caught or DuelRole.Down or DuelRole.Break or DuelRole.Toss)
            {
                s.Motion = default;
                if (role == DuelRole.Caught && self.Frame == 4 && rng.NextInt(100) < 46)
                    return new InputCommand { Buttons = Buttons.Ability };
                if (role == DuelRole.Down && self.PoseTicksLeft == 1)
                {
                    if (distance <= 1.55f && stamina >= moves.Moves[moves.FindRole(DuelRole.RisingStrike)].Cost &&
                        !s.Saving && rng.NextInt(100) < 55)
                        return new InputCommand { Buttons = Buttons.Unique };
                    // A protected stand-up is safer than rolling into a late swing.
                    if (distance < 1.8f && rng.NextInt(100) < (s.Saving ? 65 : 38)) return Hold(seen.Away);
                }
                return default;
            }
            if (s.Motion.Playing) return CpuDecision.ContinueMotion(ref s, ref cpu);

            var current = cpu.IndexOfMove((short)self.MoveId);
            if (current >= 0 && cpu.Moves[current].Use == CpuUse.Run)
                return distance > 2.22f && !s.ThreatActive ? Hold(seen.Toward) : default;

            if (self.Phase != CombatPhase.Neutral)
            {
                // Commit to a single follow-up decision after a real hit. Don't spend into a block.
                if (!s.TriedCancel && self.Has(MoveFlags.HitConfirmed) && rival.Phase == CombatPhase.Hitstun)
                {
                    s.TriedCancel = true;
                    if (current >= 0 && cpu.Moves[current].Motion == Motion.QuarterBack ||
                        !s.Saving && rng.NextInt(100) < 76)
                    {
                        var next = Pick(ref cpu, ref moves, timers, ref rng, self, distance, stamina, guarded, true, false);
                        if (next >= 0) return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, next);
                    }
                }
                return default;
            }

            bool firstLook = !s.GuardDecided;
            bool defend = CpuDecision.ShouldDefend(ref s, ref cpu, ref rng);
            var incoming = cpu.IndexOfMove((short)rival.MoveId);
            if (firstLook && s.ThreatActive)
                s.ParryPlanned = s.GuardThisThreat && incoming >= 0 && cpu.Moves[incoming].Startup >= 8 &&
                    distance <= 2.65f && !s.Saving && rng.NextInt(100) < 38;
            if (defend && rival.Phase != CombatPhase.Recovery)
            {
                if (s.ParryPlanned && incoming >= 0 && self.Posture == Posture.Standing && rival.Phase == CombatPhase.Startup &&
                    cpu.Moves[incoming].Startup - rival.Frame == 4)
                {
                    int parry = Ready(ref cpu, timers, CpuUse.Parry);
                    if (parry >= 0 && stamina >= moves.Moves[cpu.Moves[parry].MoveId].Cost)
                        return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, parry);
                }
                if (target is DuelRole.Low or DuelRole.Trip)
                {
                    s.CommittedToBlock = true;
                    return Hold(Directions.Mirror(Direction.DownBack, seen.Facing));
                }
                return CpuDecision.Defend(ref s, timers, seen, ref cpu);
            }

            if (self.Posture == Posture.Airborne)
            {
                float height = body.Position.y - opponent.Position.y;
                if (self.AirActionsUsed == 0 && body.FreeVelocity.y > 0 && height > .45f && height < 1.6f)
                {
                    var dash = Ready(ref cpu, timers, distance > 1.85f ? CpuUse.AirIn : CpuUse.AirOut);
                    if (dash >= 0 && rng.NextInt(100) < 12)
                        return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, dash);
                }
                // Give a descending strike time to become active before landing.
                if (!s.Saving && body.FreeVelocity.y < 0 && height < 1.87f && height > .52f && s.GlobalCooldown == 0)
                {
                    int air = Pick(ref cpu, ref moves, timers, ref rng, self, distance, stamina, guarded, false, false);
                    if (air >= 0) return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, air);
                }
                return default;
            }

            // Keep walking during reaction time. A neutral gap followed by forward reads as a dash.
            if (s.ReactionDelay > 0) return Hold(s.Held.Direction);
            if (self.Posture == Posture.Crouching) return default;
            if (target is DuelRole.Down or DuelRole.Rise or DuelRole.Retreat)
                return distance > 1.4f ? Hold(seen.Toward) : default;

            int swap = Ready(ref cpu, timers, CpuUse.Swap);
            bool exploit = passive && s.GuardHabit >= 48;
            bool underFire = rival.Phase is CombatPhase.Startup or CombatPhase.Active;
            if (swap >= 0 && !underFire && (guarded
                ? stamina < 35 || exploit && distance > 2.8f
                : stamina >= 65 && !exploit && (s.Pressure >= 30 || distance < 2.2f && rng.NextInt(100) < 4)))
                return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, swap);

            if (s.Saving)
            {
                int evade = Ready(ref cpu, timers, CpuUse.BackStep);
                if (distance < 1.55f && evade >= 0 && !underFire)
                    return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, evade);
                return distance < 2.9f ? Hold(seen.Away) : default;
            }

            if (s.GlobalCooldown == 0 && !underFire)
            {
                if (exploit)
                {
                    // Walk through jab range to throw. If they keep their shield low use an overhead.
                    int punish = Punish(ref cpu, ref moves, timers, rival.Posture, distance, stamina);
                    if (punish >= 0) return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, punish);
                    if (distance > 1.06f && distance < 3.2f) return Hold(seen.Toward);
                }

                bool punishWhiff = rival.Phase == CombatPhase.Recovery;
                if (distance <= 2.7f && (punishWhiff || rng.NextInt(100) < cpu.Personality.Aggression))
                {
                    int strike = Pick(ref cpu, ref moves, timers, ref rng, self, distance, stamina, guarded, false, punishWhiff);
                    if (strike >= 0) return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, strike);
                }
                if (s.MobilityDelay == 0 && stamina >= 45 && !exploit && (distance > 5.2f || distance < 2.95f))
                {
                    var use = distance > 5.2f ? CpuUse.Run : CpuUse.Jump;
                    int mobility = Ready(ref cpu, timers, use);
                    if (mobility >= 0 && rng.NextInt(100) < (use == CpuUse.Run ? 12 : 2))
                    {
                        s.MobilityDelay = 95;
                        return CpuDecision.BeginMove(ref s, timers, seen, ref cpu, mobility);
                    }
                }
            }
            return Hold(CpuDecision.Reposition(cpu.Personality, seen));
        }

        static int Ready(ref CpuBlob cpu, NativeArray<CpuCooldown> timers, CpuUse use)
        {
            for (int i = 0; i < cpu.Moves.Length; i++)
                if (cpu.Moves[i].Use == use && timers[i].Ticks == 0) return i;
            return -1;
        }

        static int Punish(ref CpuBlob cpu, ref MoveSetBlob moves, NativeArray<CpuCooldown> timers,
            Posture posture, float distance, int stamina)
        {
            int best = -1;
            for (int i = 0; i < cpu.Moves.Length; i++)
            {
                ref var hint = ref cpu.Moves[i];
                ref var move = ref moves.Moves[hint.MoveId];
                if (timers[i].Ticks > 0 || distance > hint.RangeMax || stamina < move.Cost) continue;
                if (move.Role == DuelRole.Grab) return i;
                if (posture == Posture.Crouching ? move.Role == DuelRole.Overhead && move.Posture == Posture.Standing
                    : move.Role is DuelRole.Trip or DuelRole.Low) best = i;
            }
            return best;
        }

        // Weighted reservoir sampling avoids a fixed rotation and needs no scratch allocations.
        static int Pick(ref CpuBlob cpu, ref MoveSetBlob moves, NativeArray<CpuCooldown> timers,
            ref Random rng, in MoveState self, float distance, int stamina, bool guarded, bool cancel, bool punish)
        {
            var gate = new EntryGate { Posture = self.Posture, Guarded = guarded, Stamina = stamina, Phase = self.Phase };
            int best = -1, sum = 0;
            for (int i = 0; i < cpu.Moves.Length; i++)
            {
                ref var hint = ref cpu.Moves[i];
                if (hint.Use != CpuUse.Strike && !(cancel && hint.Use == CpuUse.FollowUp)) continue;
                if (timers[i].Ticks > 0 || distance < hint.RangeMin || distance > hint.RangeMax) continue;
                ref var move = ref moves.Moves[hint.MoveId];
                if (!gate.Admits(ref move, cancel)) continue;
                if (cancel)
                {
                    ref var allowed = ref moves.Moves[self.MoveId].Gatlings;
                    bool route = false;
                    for (int j = 0; j < allowed.Length; j++) route |= allowed[j] == hint.MoveId;
                    if (!route) continue;
                }
                int weight = hint.Priority;
                if (punish && hint.Startup <= 8) weight *= 4;
                if (move.Cost + 12 > stamina && hint.Use != CpuUse.FollowUp) weight = math.max(1, weight / 4);
                sum += weight;
                if (rng.NextInt(sum) < weight) best = i;
            }
            return best;
        }

        static InputCommand Hold(Direction d) => new() { Direction = d };
    }
}
