using NUnit.Framework;

namespace Unwind.Sim.Tests.Input
{
    /// <summary><see cref="InputRecordSystem"/> in a world with no other system.</summary>
    public class InputRecordSystemTests
    {
        SimWorld _sim;

        [SetUp]
        public void SetUp() =>
            _sim = new SimWorld(default, default, default).Add<SimInputGroup, InputRecordSystem>();

        [TearDown]
        public void TearDown() => _sim.Dispose();

        InputView View(int slot)
        {
            var fighter = _sim.Fighter(slot);
            var ring = _sim.Entities.GetBuffer<InputSample>(fighter, true).AsNativeArray();
            return new InputView(ring, _sim.Get<InputCursor>(fighter), _sim.Get<Body>(fighter).Facing);
        }

        [Test]
        public void RecordsEachFighterEveryStep()
        {
            _sim.SetInput(0, Direction.Forward, Buttons.Light);
            _sim.SetInput(1, Direction.Back, Buttons.None);
            _sim.Step();

            Assert.AreEqual(1, _sim.Get<InputCursor>(_sim.Fighter(0)).Count);
            Assert.AreEqual(1, _sim.Get<InputCursor>(_sim.Fighter(1)).Count);
            Assert.AreEqual(Direction.Forward, View(0).Current.Direction);
            Assert.AreEqual(Buttons.Light, View(0).Current.Pressed);
            Assert.AreEqual(Direction.Forward, View(1).Current.Direction, "player two faces left: screen back is forward");

            _sim.SetInput(0, Direction.Down, Buttons.None);
            _sim.Step();

            var view = View(0);
            Assert.AreEqual(2, view.Count);
            Assert.AreEqual(Direction.Down, view.Current.Direction);
            Assert.AreEqual(Buttons.Light, view.Current.Released);
            Assert.AreEqual(Direction.Forward, view.At(1).Direction);
            Assert.IsTrue(MotionMatcher.Released(view, Buttons.Light));
        }

        [Test]
        public void CountStopsAtCapacity()
        {
            for (var i = 0; i < InputView.Capacity + 5; i++) _sim.Step();
            var cursor = _sim.Get<InputCursor>(_sim.Fighter(0));
            Assert.AreEqual(InputView.Capacity, cursor.Count);
            Assert.AreEqual(5, cursor.Head);
        }
    }
}
