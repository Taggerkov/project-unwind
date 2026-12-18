using System;
using NUnit.Framework;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>A step of the full simulation allocates no managed memory once warmed up.</summary>
    public class AllocationTests
    {
        const int WarmUpTicks = 600;
        const int MeasuredTicks = 3000;

        [Test]
        public void BusyFightAllocatesNothingPerStep()
        {
            using var assets = new RedeemerAssets();
            using var sim = new FullSim(assets);
            var log = BusyFight.Log();
            sim.Sim.StartMatch();
            sim.Run(log, 0, WarmUpTicks);

            var before = GC.GetAllocatedBytesForCurrentThread();
            sim.Run(log, WarmUpTicks, MeasuredTicks);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0, allocated, $"managed bytes allocated over {MeasuredTicks} steps");
        }
    }
}
