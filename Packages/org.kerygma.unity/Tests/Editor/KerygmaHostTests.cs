using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Kerygma.Tests
{
    public sealed class KerygmaFormatTests
    {
        private byte[] _buffer = new byte[2];

        [Test]
        public void Numbers_are_little_endian()
        {
            Assert.AreEqual(4, KerygmaFormat.Write(KerygmaFormat.Float32, 11.25, ref _buffer));
            CollectionAssert.AreEqual(new byte[] { 0x00, 0x00, 0x34, 0x41 }, _buffer.Take(4));
            Assert.AreEqual(4, KerygmaFormat.Write(KerygmaFormat.UInt32, 0x01020304L, ref _buffer));
            CollectionAssert.AreEqual(new byte[] { 4, 3, 2, 1 }, _buffer.Take(4));
            Assert.AreEqual(8, KerygmaFormat.Write(KerygmaFormat.Int64, -2L, ref _buffer));
            CollectionAssert.AreEqual(new byte[] { 0xFE, 255, 255, 255, 255, 255, 255, 255 }, _buffer.Take(8));
        }

        [Test]
        public void Values_outside_the_format_are_refused()
        {
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.UInt32, -1L, ref _buffer));
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.Int32, 1L << 40, ref _buffer));
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.Float32, double.NaN, ref _buffer));
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.Float32, 1e300, ref _buffer));
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.Bool, "yes", ref _buffer));
            Assert.AreEqual(-1, KerygmaFormat.Write(KerygmaFormat.Utf8, true, ref _buffer));
        }

        [Test]
        public void Describe_reads_back_what_was_written()
        {
            int n = KerygmaFormat.Write(KerygmaFormat.Float32, 52.5, ref _buffer);
            Assert.AreEqual("52.5", KerygmaFormat.Describe(KerygmaFormat.Float32, new ReadOnlySpan<byte>(_buffer, 0, n)));
            n = KerygmaFormat.Write(KerygmaFormat.Utf8, "Runde 2", ref _buffer);
            Assert.AreEqual("Runde 2", KerygmaFormat.Describe(KerygmaFormat.Utf8, new ReadOnlySpan<byte>(_buffer, 0, n)));
        }

        [Test]
        public void Json_writer_escapes_and_orders_fields()
        {
            string text = new KerygmaJson().Begin().Field("who", "p\"1").Field("damage", 12.5).Field("n", 3L)
                .Field("blocked", false).End();
            Assert.AreEqual("{\"who\":\"p\\\"1\",\"damage\":12.5,\"n\":3,\"blocked\":false}", text);
        }
    }

    public sealed class KerygmaHostTests
    {
        private KerygmaHost _host;
        private KerygmaChannel _speed, _name, _hit;
        private string _id;

        [SetUp]
        public void SetUp()
        {
            _id = "org.kerygma.unity.test-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            _host = new KerygmaHost();
            _host.Configure(_id, "KerUnity Test");
            _speed = _host.DeclareState("vehicle.speed", KerygmaFormat.Float32, "Speed in km/h");
            _name = _host.DeclareState("player.name", KerygmaFormat.Utf8, "Display name");
            _hit = _host.DeclareEvent("combat.hit", KerygmaFormat.Json, "One resolved hit");
        }

        [TearDown]
        public void TearDown() => _host.Stop(true);

        /// <summary>Runs consumer work on another thread while this one keeps flushing the host,
        /// as a game loop would.</summary>
        private T Serve<T>(Func<T> consumerWork)
        {
            Task<T> task = Task.Run(consumerWork);
            DateTime deadline = DateTime.UtcNow.AddSeconds(10);
            while (!task.IsCompleted)
            {
                Assert.Less(DateTime.UtcNow, deadline, "the consumer did not finish in time");
                _host.Flush();
                Thread.Sleep(1);
            }
            return task.Result;
        }

        [Test]
        public void Declarations_are_validated()
        {
            Assert.IsTrue(_speed.IsValid);
            Assert.IsFalse(_host.DeclareState("vehicle.speed", KerygmaFormat.Float32).IsValid, "duplicate key");
            Assert.IsFalse(_host.DeclareState("x", "f16").IsValid, "unknown format");
            StringAssert.Contains("Invalid or duplicate", _host.Error);
        }

        [Test]
        public void Bad_host_id_fails_to_start()
        {
            var host = new KerygmaHost();
            host.Configure("Not A Valid Id", "x");
            Assert.IsFalse(host.Start());
            Assert.IsNotEmpty(host.Error);
        }

        [Test]
        public void Start_binds_an_endpoint_that_discovery_lists()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.IsNotEmpty(_host.Endpoint);
            CollectionAssert.Contains(TestConsumer.Discover(), _host.Endpoint);
            Assert.IsFalse(_host.DeclareState("late", KerygmaFormat.Bool).IsValid, "no declaration while running");
        }

        [Test]
        public void Listing_carries_names_classes_and_formats()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            string endpoint = _host.Endpoint;
            var channels = Serve(() =>
            {
                using (var consumer = new TestConsumer())
                {
                    Assert.AreEqual(0, consumer.Connect(endpoint));
                    return consumer.List();
                }
            });
            var named = channels.Where(c => c.id != 0).OrderBy(c => c.id).ToList();
            Assert.AreEqual(3, named.Count);
            Assert.AreEqual("vehicle.speed", named[0].name);
            Assert.AreEqual(KerygmaNative.ClassState, named[0].cls);
            Assert.AreEqual("f32-le Speed in km/h", named[0].desc);
            Assert.AreEqual("combat.hit", named[2].name);
            Assert.AreEqual(KerygmaNative.ClassEvent, named[2].cls);
        }

        [Test]
        public void Request_is_answered_with_the_latest_state()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.IsTrue(_host.Publish(_speed, 11.25f));
            Assert.IsTrue(_host.Publish(_speed, 52.5f));
            string endpoint = _host.Endpoint;
            byte[] answer = Serve(() =>
            {
                using (var consumer = new TestConsumer())
                {
                    Assert.AreEqual(0, consumer.Connect(endpoint));
                    consumer.Label("org.kerygma.unity.tests", "Tests");
                    return consumer.Request(1, Array.Empty<byte>(), out _, out _);
                }
            });
            CollectionAssert.AreEqual(BitConverter.GetBytes(52.5f), answer);
            Assert.AreEqual(1, _host.Answered);
        }

        [Test]
        public void Request_without_a_value_or_on_an_event_is_declined()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            string endpoint = _host.Endpoint;
            var declines = Serve(() =>
            {
                using (var consumer = new TestConsumer())
                {
                    consumer.Connect(endpoint);
                    consumer.Request(2, Array.Empty<byte>(), out int noValue, out _);
                    consumer.Request(3, Array.Empty<byte>(), out int onEvent, out _);
                    consumer.Request(1, new byte[] { 1 }, out int withPayload, out _);
                    return (noValue, onEvent, withPayload);
                }
            });
            Assert.AreEqual(KerygmaNative.DeclineFiltered, declines.noValue);
            Assert.AreEqual(KerygmaNative.DeclineFiltered, declines.onEvent);
            Assert.AreEqual(KerygmaNative.DeclineFiltered, declines.withPayload);
            Assert.AreEqual(3, _host.Declined);
        }

        [Test]
        public void Cleared_state_is_declined_until_published_again()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.IsTrue(_host.Publish(_speed, 30f));
            Assert.IsTrue(_host.Clear(_speed));
            Assert.IsFalse(_host.Clear(_hit), "an event channel holds no value");
            string endpoint = _host.Endpoint;
            using (var consumer = new TestConsumer())
            {
                Serve(() => consumer.Connect(endpoint));
                int declined = Serve(() =>
                {
                    consumer.Request(1, Array.Empty<byte>(), out int reason, out _);
                    return reason;
                });
                Assert.AreEqual(KerygmaNative.DeclineFiltered, declined);
                Assert.IsTrue(_host.Publish(_speed, 30f), "the same value is sent again after a clear");
                byte[] answer = Serve(() => consumer.Request(1, Array.Empty<byte>(), out _, out _));
                CollectionAssert.AreEqual(BitConverter.GetBytes(30f), answer);
            }
        }

        [Test]
        public void Handler_receives_the_request_and_answers()
        {
            var host = new KerygmaHost();
            host.Configure(_id + "-h", "Handler");
            host.DeclareState("echo", KerygmaFormat.Bytes, "Returns the request reversed",
                request =>
                {
                    byte[] copy = request.ToArray();
                    Array.Reverse(copy);
                    return copy;
                });
            Assert.IsTrue(host.Start(), host.Error);
            _host = host; // served and stopped by the fixture
            string endpoint = host.Endpoint;
            byte[] answer = Serve(() =>
            {
                using (var consumer = new TestConsumer())
                {
                    consumer.Connect(endpoint);
                    return consumer.Request(1, new byte[] { 1, 2, 3 }, out _, out _);
                }
            });
            CollectionAssert.AreEqual(new byte[] { 3, 2, 1 }, answer);
        }

        [Test]
        public void State_is_sent_on_change_only_and_events_always()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            string endpoint = _host.Endpoint;
            using (var consumer = new TestConsumer())
            {
                Assert.AreEqual(0, Serve(() => consumer.Connect(endpoint)));
                // Let the host see the connection before publishing.
                Serve(() => consumer.List());

                Assert.IsTrue(_host.Publish(_name, "Redeemer"));
                Assert.IsTrue(_host.Publish(_name, "Redeemer"));
                Assert.AreEqual(1, _host.Emitted, "an unchanged state is not sent again");
                Assert.IsTrue(_host.EmitEvent(_hit, "{\"n\":1}"));
                Assert.IsTrue(_host.EmitEvent(_hit, "{\"n\":1}"));
                Assert.AreEqual(3, _host.Emitted, "every event is sent");

                var first = Serve(() => consumer.Next(2000));
                var second = Serve(() => consumer.Next(2000));
                var third = Serve(() => consumer.Next(2000));
                Assert.AreEqual(2u, first.channel);
                Assert.AreEqual("Redeemer", Encoding.UTF8.GetString(first.data));
                Assert.AreEqual(3u, second.channel);
                Assert.AreEqual(3u, third.channel);
            }
        }

        [Test]
        public void Wrong_type_or_class_is_refused()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.IsFalse(_host.Publish(_speed, "fast"));
            StringAssert.Contains("vehicle.speed", _host.Error);
            Assert.IsFalse(_host.Publish(_hit, "{}"), "an event channel takes EmitEvent");
            Assert.IsFalse(_host.EmitEvent(_speed, 1f), "a state channel takes Publish");
            Assert.IsFalse(_host.Publish(default(KerygmaChannel), 1f));
        }

        [Test]
        public void Host_restarts_on_the_same_endpoint()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            string endpoint = _host.Endpoint;
            _host.Stop();
            Assert.IsFalse(_host.Running);
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.AreEqual(endpoint, _host.Endpoint);
        }

        [Test]
        public void Consumers_are_counted_and_labelled()
        {
            Assert.IsTrue(_host.Start(), _host.Error);
            string endpoint = _host.Endpoint, label = null;
            _host.ConsumerLabelled += (_, id, name) => label = id + "|" + name;
            using (var consumer = new TestConsumer())
            {
                Serve(() => consumer.Connect(endpoint));
                Serve(() =>
                {
                    consumer.Label("org.kerygma.unity.tests", "Tests");
                    return consumer.List();
                });
                Assert.AreEqual(1, _host.Connected);
                Assert.AreEqual("org.kerygma.unity.tests|Tests", label);
            }
            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (_host.Connected != 0 && DateTime.UtcNow < deadline)
            {
                _host.Flush();
                Thread.Sleep(1);
            }
            Assert.AreEqual(0, _host.Connected);
        }

        [Test]
        public void Due_paces_by_rate()
        {
            _host.Rate = 10;
            Assert.IsFalse(_host.Due(1f), "never due while stopped");
            Assert.IsTrue(_host.Start(), _host.Error);
            Assert.IsTrue(_host.Due(0f), "due at once after start");
            int due = 0;
            for (int i = 0; i < 60; i++)
                if (_host.Due(1f / 60f))
                    due++;
            Assert.That(due, Is.InRange(9, 11));
        }
    }
}
