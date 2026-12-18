using System;
using Unity.Entities;
using Unwind.Input;
using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>
    /// Who drives each fighter of a match, and the per-step input of the slots a player drives. A slot
    /// nobody drives gets neutral input; a CPU slot is written by the simulation itself.
    /// </summary>
    public sealed class SlotControllers
    {
        readonly SimWorld _sim;
        readonly PlayerRegistry _players;
        readonly Func<int, BlobAssetReference<CpuBlob>> _cpuOf;
        readonly SlotControl[] _controls = new SlotControl[2];

        /// <summary>Controllers of the fighters of <paramref name="sim"/>, all idle until set.</summary>
        /// <param name="sim">The match.</param>
        /// <param name="players">The joined players and their devices.</param>
        /// <param name="cpuOf">The CPU data of a slot, built on first use; the caller owns it.</param>
        public SlotControllers(SimWorld sim, PlayerRegistry players, Func<int, BlobAssetReference<CpuBlob>> cpuOf)
        {
            _sim = sim;
            _players = players;
            _cpuOf = cpuOf;
            _controls[0] = _controls[1] = SlotControl.Idle;
        }

        /// <summary>Who drives the fighter in <paramref name="slot"/>.</summary>
        public SlotControl this[int slot] => _controls[slot];

        /// <summary>Hands the fighter in <paramref name="slot"/> to <paramref name="control"/>; the CPU is attached the first time it is given a slot. Call between steps.</summary>
        public void Set(int slot, SlotControl control)
        {
            var fighter = _sim.Fighter(slot);
            if (control.Kind == ControllerKind.Cpu && !_sim.Entities.HasComponent<CpuProfile>(fighter))
                CpuSetup.Attach(_sim, slot, _cpuOf(slot));
            var combatant = _sim.Get<Combatant>(fighter);
            combatant.Controller = control.Kind;
            _sim.Set(fighter, combatant);
            _controls[slot] = control;
        }

        /// <summary>Samples the players' devices into the fighters' input for the next step; a player driving both slots is sampled once.</summary>
        public void WriteInputs()
        {
            var first = Command(0);
            Write(0, first);
            Write(1, _controls[1] == _controls[0] ? first : Command(1));
        }

        /// <summary>Drops what the players' devices latched, so nothing pressed before the match carries into it.</summary>
        public void FlushDevices()
        {
            foreach (var control in _controls)
                DeviceOf(control)?.Flush();
        }

        /// <summary>The input of a slot's player this tick; neutral when no player's device drives the slot.</summary>
        InputCommand Command(int slot) => DeviceOf(_controls[slot])?.Sample() ?? default;

        PlayerDevice DeviceOf(SlotControl control)
        {
            if (control.Kind != ControllerKind.Player) return null;
            var linker = _players.Get(control.Player);
            return linker ? linker.Device : null;
        }

        void Write(int slot, InputCommand command)
        {
            if (_controls[slot].Kind != ControllerKind.Cpu) _sim.SetInput(slot, command.Direction, command.Buttons);
        }
    }
}
