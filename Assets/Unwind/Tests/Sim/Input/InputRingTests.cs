using NUnit.Framework;
using Unity.Collections;

namespace Unwind.Sim.Tests.Input
{
    /// <summary><see cref="InputRing"/>: edges, screen space storage, wrap-around and flush.</summary>
    public class InputRingTests
    {
        NativeArray<InputSample> _ring;

        [SetUp]
        public void SetUp() => _ring = new NativeArray<InputSample>(InputView.Capacity, Allocator.Persistent);

        [TearDown]
        public void TearDown() => _ring.Dispose();

        static InputCommand Command(Direction direction, Buttons buttons = Buttons.None) =>
            new InputCommand { Direction = direction, Buttons = buttons };

        [Test]
        public void SampleEdges()
        {
            var cursor = default(InputCursor);
            cursor = InputRing.Push(_ring, cursor, Command(Direction.Neutral, Buttons.Light));
            AssertSample(_ring[cursor.Head], Buttons.Light, Buttons.Light, Buttons.None);

            cursor = InputRing.Push(_ring, cursor, Command(Direction.Neutral, Buttons.Light | Buttons.Medium));
            AssertSample(_ring[cursor.Head], Buttons.Light | Buttons.Medium, Buttons.Medium, Buttons.None);

            cursor = InputRing.Push(_ring, cursor, Command(Direction.Neutral, Buttons.Medium | Buttons.Guard));
            AssertSample(_ring[cursor.Head], Buttons.Medium | Buttons.Guard, Buttons.Guard, Buttons.Light);

            cursor = InputRing.Push(_ring, cursor, Command(Direction.Neutral));
            AssertSample(_ring[cursor.Head], Buttons.None, Buttons.None, Buttons.Medium | Buttons.Guard);
        }

        [Test]
        public void FlushTakesEdgesAgainstNeutral()
        {
            var cursor = InputRing.Push(_ring, default, Command(Direction.Down, Buttons.Heavy));
            cursor = InputRing.Push(_ring, cursor, Command(Direction.Down, Buttons.Heavy));
            AssertSample(_ring[cursor.Head], Buttons.Heavy, Buttons.None, Buttons.None);

            cursor.Count = 0;
            cursor = InputRing.Push(_ring, cursor, Command(Direction.Down, Buttons.Heavy));
            Assert.AreEqual(1, cursor.Count);
            AssertSample(_ring[cursor.Head], Buttons.Heavy, Buttons.Heavy, Buttons.None);

            var view = new InputView(_ring, cursor, 1);
            Assert.AreEqual(Direction.Down, view.Current.Direction);
            Assert.AreEqual(Direction.Neutral, view.At(1).Direction);
        }

        [Test]
        public void StoresScreenSpace()
        {
            var cursor = InputRing.Push(_ring, default, Command(Direction.DownForward));
            Assert.AreEqual(Direction.DownForward, _ring[cursor.Head].Direction);
            Assert.AreEqual(Direction.DownBack, new InputView(_ring, cursor, -1).Current.Direction);
            Assert.AreEqual(Direction.DownForward, new InputView(_ring, cursor, 1).Current.Direction);
        }

        [Test]
        public void WrapsAroundPastCapacity()
        {
            const int pushes = InputView.Capacity + 17;
            var cursor = default(InputCursor);
            for (var i = 0; i < pushes; i++)
                cursor = InputRing.Push(_ring, cursor, Command(DirectionOf(i), ButtonsOf(i)));

            Assert.AreEqual(InputView.Capacity, cursor.Count);
            Assert.AreEqual(pushes % InputView.Capacity, cursor.Head);

            var view = new InputView(_ring, cursor, 1);
            for (var ago = 0; ago < InputView.Capacity; ago++)
            {
                var i = pushes - 1 - ago;
                Assert.AreEqual(DirectionOf(i), view.At(ago).Direction, $"direction {ago} ticks ago");
                Assert.AreEqual(ButtonsOf(i), view.At(ago).Held, $"buttons {ago} ticks ago");
            }
            Assert.AreEqual(default(InputSample), view.At(InputView.Capacity));
        }

        static Direction DirectionOf(int i) => (Direction)(i % 4 + 1);

        static Buttons ButtonsOf(int i) => (Buttons)(i % 7);

        static void AssertSample(InputSample sample, Buttons held, Buttons pressed, Buttons released)
        {
            Assert.AreEqual(held, sample.Held, "held");
            Assert.AreEqual(pressed, sample.Pressed, "pressed");
            Assert.AreEqual(released, sample.Released, "released");
        }
    }
}
