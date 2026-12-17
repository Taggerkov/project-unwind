using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Kerygma
{
    /// <summary>A declared channel. Keep the value <see cref="KerygmaHost.DeclareState"/> returns and
    /// pass it to the per-tick calls, which then skip the lookup by name.</summary>
    public readonly struct KerygmaChannel
    {
        internal readonly int Index;

        internal KerygmaChannel(int index) => Index = index;

        /// <summary>False for the value a failed declaration returns.</summary>
        public bool IsValid => Index > 0;
    }

    /// <summary>Answers a request on a state channel. Return the octets of the answer, or null to
    /// decline. The request is only valid during the call.</summary>
    public delegate byte[] KerygmaRequestHandler(ReadOnlySpan<byte> request);

    /// <summary>
    /// A Kerygma host: the game declares a public surface of state and event channels, publishes
    /// values, and answers requests. Declare first, then <see cref="Start"/>, then call
    /// <see cref="Flush"/> once per tick or frame, also while the game is paused.
    /// All calls belong to one thread, normally Unity's main thread. No call waits for socket I/O.
    /// </summary>
    public sealed unsafe class KerygmaHost : IDisposable
    {
        internal sealed class Slot
        {
            public string Key;
            public string Format;
            public string Description;
            public bool Event;
            public KerygmaRequestHandler Handler;
            public byte[] Last = Array.Empty<byte>();
            public int LastLength = -1; // -1: no value yet
            public long Sent;
        }

        private const int EventsPerFlush = 128;

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly Dictionary<string, int> _byKey = new Dictionary<string, int>();
        private readonly Dictionary<ulong, string> _consumers = new Dictionary<ulong, string>();
        private byte[] _scratch = new byte[64];
        private IntPtr _host;
        private string _id = "";
        private string _title = "";
        private float _elapsed;

        /// <summary>The last failure, empty when none. Calls that return false set it.</summary>
        public string Error { get; private set; } = "";

        /// <summary>True between a successful <see cref="Start"/> and <see cref="Stop"/>.</summary>
        public bool Running => _host != IntPtr.Zero;

        /// <summary>The endpoint name consumers discover, empty while stopped.</summary>
        public string Endpoint { get; private set; } = "";

        /// <summary>How many times per second <see cref="Due"/> returns true.</summary>
        public int Rate { get; set; } = 30;

        /// <summary>Connection cap; zero keeps the library's default of 16. Read at <see cref="Start"/>.</summary>
        public uint MaxConnections { get; set; }

        /// <summary>Largest frame in octets; zero keeps the default of 65536. Read at <see cref="Start"/>.</summary>
        public uint MaxFrame { get; set; }

        /// <summary>Octets held per slow consumer; zero keeps the default of 262144. Read at <see cref="Start"/>.</summary>
        public uint OutboundBudget { get; set; }

        /// <summary>Consumers connected now.</summary>
        public int Connected => _consumers.Count;

        /// <summary>Values and events handed to the library since start.</summary>
        public long Emitted { get; private set; }

        /// <summary>Requests answered since start.</summary>
        public long Answered { get; private set; }

        /// <summary>Requests declined since start.</summary>
        public long Declined { get; private set; }

        /// <summary>A consumer finished the opening exchange.</summary>
        public event Action<ulong> ConsumerConnected;

        /// <summary>A consumer sent its courtesy label (application id, display name). Unverified.</summary>
        public event Action<ulong, string, string> ConsumerLabelled;

        /// <summary>A consumer's connection ended.</summary>
        public event Action<ulong> ConsumerDisconnected;

        internal IReadOnlyList<Slot> Slots => _slots;
        internal IReadOnlyDictionary<ulong, string> Consumers => _consumers;
        internal string Id => _id;
        internal string Title => _title;
        internal bool StartedWhilePlaying { get; private set; }

        /// <summary>Sets the host's application id (lowercase letters, digits, dots and hyphens) and
        /// display name, and clears earlier declarations. Ignored while running.</summary>
        public void Configure(string id, string title)
        {
            if (Running) return;
            _id = id ?? "";
            _title = title ?? "";
            _slots.Clear();
            _byKey.Clear();
            Error = "";
        }

        /// <summary>Declares a state channel: the newest value replaces the previous one, and a request
        /// with an empty payload is answered with it. With a <paramref name="handler"/>, requests go
        /// to the handler instead.</summary>
        public KerygmaChannel DeclareState(string key, string format, string description = "",
            KerygmaRequestHandler handler = null) => Declare(key, format, description, false, handler);

        /// <summary>Declares an event channel: every occurrence is sent, and a slow consumer is told
        /// how many it lost. Requests on it are declined.</summary>
        public KerygmaChannel DeclareEvent(string key, string format, string description = "") =>
            Declare(key, format, description, true, null);

        private KerygmaChannel Declare(string key, string format, string description, bool isEvent,
            KerygmaRequestHandler handler)
        {
            if (Running || string.IsNullOrEmpty(key) || _byKey.ContainsKey(key) || !KerygmaFormat.IsKnown(format))
            {
                Error = "Invalid or duplicate declaration: " + key;
                return default;
            }
            _slots.Add(new Slot
            {
                Key = key, Format = format, Description = description ?? "", Event = isEvent, Handler = handler
            });
            _byKey[key] = _slots.Count;
            return new KerygmaChannel(_slots.Count);
        }

        /// <summary>The channel declared under <paramref name="key"/>, or an invalid one.</summary>
        public KerygmaChannel Channel(string key) =>
            _byKey.TryGetValue(key, out int index) ? new KerygmaChannel(index) : default;

        /// <summary>Binds the endpoint and starts serving. Returns false with <see cref="Error"/> set
        /// if the platform has no library, the surface is refused, or the endpoint is taken.</summary>
        public bool Start()
        {
            if (Running) return true;
            if (!KerygmaNative.Supported)
            {
                Error = "Kerygma is not available on this platform";
                return false;
            }
            KerygmaRuntime.WaitForClosing(); // an earlier host of this game may still hold the endpoint
            try
            {
                return StartNative();
            }
            catch (DllNotFoundException e)
            {
                Error = "Kerygma native library unavailable: " + e.Message;
                return false;
            }
            catch (EntryPointNotFoundException e)
            {
                Error = "Kerygma native library is of another version: " + e.Message;
                return false;
            }
        }

        private bool StartNative()
        {
            IntPtr surface;
            fixed (byte* id = KerygmaNative.Z(_id), title = KerygmaNative.Z(_title))
                surface = KerygmaNative.kerygma_surface_new(id, title);
            if (surface == IntPtr.Zero)
            {
                Error = "Invalid host id or name: " + _id;
                return false;
            }
            var ids = new uint[_slots.Count];
            for (int i = 0; i < _slots.Count; i++)
            {
                Slot slot = _slots[i];
                ids[i] = (uint)(i + 1);
                string text = (slot.Format + " " + slot.Description).Trim();
                byte[] desc = System.Text.Encoding.UTF8.GetBytes(text);
                int status;
                fixed (byte* name = KerygmaNative.Z(slot.Key), d = desc)
                    status = KerygmaNative.kerygma_surface_declare(surface, ids[i],
                        slot.Event ? KerygmaNative.ClassEvent : KerygmaNative.ClassState, name,
                        desc.Length == 0 ? null : d, (UIntPtr)desc.Length);
                if (status != KerygmaNative.Ok)
                {
                    KerygmaNative.kerygma_surface_free(surface);
                    Error = slot.Key + ": " + KerygmaNative.Describe(status);
                    return false;
                }
            }
            int made;
            fixed (uint* p = ids)
                made = KerygmaNative.kerygma_surface_public(surface, ids.Length == 0 ? null : p, (UIntPtr)ids.Length);
            if (made != KerygmaNative.Ok)
            {
                KerygmaNative.kerygma_surface_free(surface);
                Error = KerygmaNative.Describe(made);
                return false;
            }
            var options = new KerygmaNative.HostOptions
            {
                MaxConnections = MaxConnections, MaxFrame = MaxFrame, OutboundBudget = OutboundBudget
            };
            IntPtr host;
            int started = KerygmaNative.kerygma_host_start(surface, &options, &host); // consumes the surface
            if (started != KerygmaNative.Ok)
            {
                Error = KerygmaNative.Describe(started);
                return false;
            }
            _host = host;
            Endpoint = KerygmaNative.Text(KerygmaNative.kerygma_host_endpoint(host));
            Error = "";
            Emitted = Answered = Declined = 0;
            _elapsed = 1f;
            StartedWhilePlaying = UnityEngine.Application.isPlaying;
            KerygmaRuntime.Track(this);
            return true;
        }

        /// <summary>Paces publishing: add the frame's or tick's duration and publish when this returns
        /// true. It does so <see cref="Rate"/> times per second, and at once after a start.</summary>
        public bool Due(float deltaSeconds)
        {
            _elapsed += deltaSeconds;
            float interval = 1f / Math.Max(1, Rate);
            if (!Running || _elapsed + 0.000001f < interval) return false;
            _elapsed = _elapsed < 2 * interval ? Math.Max(0f, _elapsed - interval) : 0f;
            return true;
        }

        // Publishing. A state value is sent only when its octets differ from the last ones sent.

        public bool Publish(KerygmaChannel channel, float value) => Send(channel, false, Number(channel, value));
        public bool Publish(KerygmaChannel channel, double value) => Send(channel, false, Number(channel, value));
        public bool Publish(KerygmaChannel channel, int value) => Send(channel, false, Integer(channel, value));
        public bool Publish(KerygmaChannel channel, uint value) => Send(channel, false, Integer(channel, value));
        public bool Publish(KerygmaChannel channel, long value) => Send(channel, false, Integer(channel, value));
        public bool Publish(KerygmaChannel channel, bool value) =>
            Send(channel, false, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);
        public bool Publish(KerygmaChannel channel, string value) =>
            Send(channel, false, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);
        public bool Publish(KerygmaChannel channel, ReadOnlySpan<byte> value) =>
            Send(channel, false, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);

        public bool Publish(string key, float value) => Publish(Channel(key), value);
        public bool Publish(string key, double value) => Publish(Channel(key), value);
        public bool Publish(string key, int value) => Publish(Channel(key), value);
        public bool Publish(string key, uint value) => Publish(Channel(key), value);
        public bool Publish(string key, long value) => Publish(Channel(key), value);
        public bool Publish(string key, bool value) => Publish(Channel(key), value);
        public bool Publish(string key, string value) => Publish(Channel(key), value);

        /// <summary>Withdraws a state value, for instance when its owner leaves the scene: a later
        /// request is declined until a value is published again. Nothing is sent.</summary>
        public bool Clear(KerygmaChannel channel)
        {
            if (!Running || !channel.IsValid || channel.Index > _slots.Count || _slots[channel.Index - 1].Event)
                return false;
            _slots[channel.Index - 1].LastLength = -1;
            return true;
        }

        public bool Clear(string key) => Clear(Channel(key));

        // Events. Every call is sent.

        public bool EmitEvent(KerygmaChannel channel, float value) => Send(channel, true, Number(channel, value));
        public bool EmitEvent(KerygmaChannel channel, double value) => Send(channel, true, Number(channel, value));
        public bool EmitEvent(KerygmaChannel channel, int value) => Send(channel, true, Integer(channel, value));
        public bool EmitEvent(KerygmaChannel channel, uint value) => Send(channel, true, Integer(channel, value));
        public bool EmitEvent(KerygmaChannel channel, long value) => Send(channel, true, Integer(channel, value));
        public bool EmitEvent(KerygmaChannel channel, bool value) =>
            Send(channel, true, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);
        public bool EmitEvent(KerygmaChannel channel, string value) =>
            Send(channel, true, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);
        public bool EmitEvent(KerygmaChannel channel, ReadOnlySpan<byte> value) =>
            Send(channel, true, Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2);

        public bool EmitEvent(string key, string value) => EmitEvent(Channel(key), value);
        public bool EmitEvent(string key, long value) => EmitEvent(Channel(key), value);
        public bool EmitEvent(string key, double value) => EmitEvent(Channel(key), value);
        public bool EmitEvent(string key, bool value) => EmitEvent(Channel(key), value);

        private bool Ready(KerygmaChannel channel) =>
            Running && channel.IsValid && channel.Index <= _slots.Count;

        private int Number(KerygmaChannel channel, double value) =>
            Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2;

        private int Integer(KerygmaChannel channel, long value) =>
            Ready(channel) ? KerygmaFormat.Write(_slots[channel.Index - 1].Format, value, ref _scratch) : -2;

        /// <summary>Sends the first <paramref name="length"/> octets of the scratch buffer.
        /// -1 means the value did not fit the format, -2 that the host or channel is not ready.</summary>
        private bool Send(KerygmaChannel channel, bool asEvent, int length)
        {
            if (length == -2) return false;
            Slot slot = _slots[channel.Index - 1];
            if (slot.Event != asEvent) return false;
            if (length < 0)
            {
                Error = "Invalid " + slot.Format + " for " + slot.Key;
                return false;
            }
            if (!asEvent && slot.LastLength == length &&
                new ReadOnlySpan<byte>(_scratch, 0, length).SequenceEqual(new ReadOnlySpan<byte>(slot.Last, 0, length)))
                return true;
            int status;
            fixed (byte* p = _scratch)
                status = KerygmaNative.kerygma_host_emit(_host, (uint)channel.Index, length == 0 ? null : p,
                    (UIntPtr)length);
            if (status != KerygmaNative.Ok)
            {
                Error = slot.Key + ": " + KerygmaNative.Describe(status);
                return false;
            }
            if (!asEvent)
            {
                if (slot.Last.Length < length) slot.Last = new byte[Math.Max(length, 16)];
                Buffer.BlockCopy(_scratch, 0, slot.Last, 0, length);
                slot.LastLength = length;
            }
            slot.Sent++;
            Emitted++;
            return true;
        }

        /// <summary>Hands the queued output to the I/O thread and serves what consumers asked since the
        /// last call: at most 128 events, so a flood cannot hold the frame.</summary>
        public void Flush()
        {
            if (!Running) return;
            KerygmaNative.HostEvent e;
            for (int i = 0; i < EventsPerFlush; i++)
            {
                int got = KerygmaNative.kerygma_host_poll(_host, &e);
                if (got == 0) break;
                if (got < 0)
                {
                    Error = KerygmaNative.Describe(got);
                    Stop();
                    return;
                }
                switch (e.Kind)
                {
                    case KerygmaNative.HostConnected:
                        _consumers[e.Consumer] = "";
                        ConsumerConnected?.Invoke(e.Consumer);
                        break;
                    case KerygmaNative.HostLabel:
                        string id = KerygmaNative.Text(e.Id), name = KerygmaNative.Text(e.Name);
                        _consumers[e.Consumer] = name.Length > 0 ? name + " (" + id + ")" : id;
                        ConsumerLabelled?.Invoke(e.Consumer, id, name);
                        break;
                    case KerygmaNative.HostRequest:
                        Serve(e);
                        break;
                    case KerygmaNative.HostAnswerTooLarge:
                        KerygmaNative.kerygma_host_decline(_host, e.Consumer, e.Ticket, KerygmaNative.DeclineFiltered);
                        Declined++;
                        break;
                    case KerygmaNative.HostDisconnected:
                        _consumers.Remove(e.Consumer);
                        ConsumerDisconnected?.Invoke(e.Consumer);
                        break;
                }
                if (!Running) return; // a handler stopped the host
            }
            KerygmaNative.kerygma_host_flush(_host);
        }

        private void Serve(in KerygmaNative.HostEvent e)
        {
            int index = (int)e.Channel - 1;
            Slot slot = index >= 0 && index < _slots.Count ? _slots[index] : null;
            ulong consumer = e.Consumer, ticket = e.Ticket;
            int length = (int)e.Len;
            if (slot != null && slot.Handler != null)
            {
                byte[] answer = null;
                try
                {
                    answer = slot.Handler(new ReadOnlySpan<byte>(e.Data, length));
                }
                catch (Exception error)
                {
                    UnityEngine.Debug.LogException(error);
                }
                if (answer != null && Running)
                {
                    fixed (byte* p = answer)
                        KerygmaNative.kerygma_host_answer(_host, consumer, ticket, answer.Length == 0 ? null : p,
                            (UIntPtr)answer.Length);
                    Answered++;
                    return;
                }
            }
            else if (slot != null && !slot.Event && length == 0 && slot.LastLength >= 0)
            {
                fixed (byte* p = slot.Last)
                    KerygmaNative.kerygma_host_answer(_host, consumer, ticket, slot.LastLength == 0 ? null : p,
                        (UIntPtr)slot.LastLength);
                Answered++;
                return;
            }
            if (!Running) return;
            KerygmaNative.kerygma_host_decline(_host, consumer, ticket, KerygmaNative.DeclineFiltered);
            Declined++;
        }

        /// <summary>Closes every connection and releases the endpoint. The closing writes happen on a
        /// background thread, so the call returns at once; a later <see cref="Start"/> waits for them.</summary>
        public void Stop() => Stop(false);

        internal void Stop(bool wait)
        {
            if (!Running) return;
            IntPtr host = _host;
            _host = IntPtr.Zero;
            Endpoint = "";
            _consumers.Clear();
            foreach (Slot slot in _slots) slot.LastLength = -1;
            KerygmaRuntime.Release(this, host, wait);
        }

        public void Dispose() => Stop();
    }

    /// <summary>Keeps track of running hosts so that none outlives the player or an editor reload:
    /// freeing a host joins its I/O thread, and an endpoint left bound would block the next start.</summary>
    internal static class KerygmaRuntime
    {
        private static readonly List<KerygmaHost> Live = new List<KerygmaHost>();
        private static readonly List<Task> Closing = new List<Task>();
        private static bool _hooked;

        /// <summary>The hosts that are running, for the editor window.</summary>
        public static IReadOnlyList<KerygmaHost> Hosts => Live;

        public static void Track(KerygmaHost host)
        {
            if (!_hooked)
            {
                _hooked = true;
                UnityEngine.Application.quitting += () => StopAll(false);
#if UNITY_EDITOR
                UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += () => StopAll(false);
                UnityEditor.EditorApplication.playModeStateChanged += change =>
                {
                    if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode) StopAll(true);
                };
#endif
            }
            Live.Add(host);
        }

        public static void Release(KerygmaHost host, IntPtr handle, bool wait)
        {
            Live.Remove(host);
            if (wait)
            {
                KerygmaNative.kerygma_host_free(handle);
                return;
            }
            lock (Closing) Closing.Add(Task.Run(() => KerygmaNative.kerygma_host_free(handle)));
        }

        public static void WaitForClosing()
        {
            Task[] tasks;
            lock (Closing)
            {
                tasks = Closing.ToArray();
                Closing.Clear();
            }
            foreach (Task task in tasks)
            {
                try
                {
                    task.Wait();
                }
                catch (AggregateException)
                {
                }
            }
        }

        private static void StopAll(bool onlyPlayMode)
        {
            for (int i = Live.Count - 1; i >= 0; i--)
                if (!onlyPlayMode || Live[i].StartedWhilePlaying)
                    Live[i].Stop(true);
            WaitForClosing();
        }
    }
}
