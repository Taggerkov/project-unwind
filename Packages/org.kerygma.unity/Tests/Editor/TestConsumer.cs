using System;
using System.Collections.Generic;
using System.Text;

namespace Kerygma.Tests
{
    /// <summary>A blocking consumer over the same library, for the tests only.</summary>
    internal sealed unsafe class TestConsumer : IDisposable
    {
        private IntPtr _handle;

        public static string[] Discover()
        {
            UIntPtr len;
            KerygmaNative.kerygma_discover(null, null, UIntPtr.Zero, &len);
            var buffer = new byte[(int)len + 256];
            int status;
            fixed (byte* p = buffer)
                status = KerygmaNative.kerygma_discover(null, p, (UIntPtr)buffer.Length, &len);
            if (status != KerygmaNative.Ok) return Array.Empty<string>();
            return Encoding.UTF8.GetString(buffer, 0, (int)len).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        public int Connect(string endpoint)
        {
            IntPtr handle;
            int status;
            fixed (byte* e = KerygmaNative.Z(endpoint))
                status = KerygmaNative.kerygma_consumer_connect(e, null, &handle);
            if (status == KerygmaNative.Ok) _handle = handle;
            return status;
        }

        public int Label(string id, string name)
        {
            fixed (byte* i = KerygmaNative.Z(id), n = KerygmaNative.Z(name))
                return KerygmaNative.kerygma_consumer_label(_handle, i, n);
        }

        /// <summary>Channel names with their class and description, in listing order.</summary>
        public List<(uint id, uint cls, string name, string desc)> List()
        {
            var result = new List<(uint, uint, string, string)>();
            IntPtr listing;
            if (KerygmaNative.kerygma_consumer_list(_handle, &listing) != KerygmaNative.Ok) return null;
            int count = (int)KerygmaNative.kerygma_listing_len(listing);
            for (int i = 0; i < count; i++)
            {
                KerygmaNative.Channel channel;
                KerygmaNative.kerygma_listing_channel(listing, (UIntPtr)i, &channel);
                result.Add((channel.Id, channel.Class, KerygmaNative.Text(channel.Name),
                    Encoding.UTF8.GetString(channel.Desc, (int)channel.DescLen)));
            }
            KerygmaNative.kerygma_listing_free(listing);
            return result;
        }

        /// <summary>Blocks until the host replies. Returns the answer, or null with the decline reason.</summary>
        public byte[] Request(uint channel, byte[] payload, out int declined, out int status)
        {
            KerygmaNative.Reply reply;
            fixed (byte* p = payload)
                status = KerygmaNative.kerygma_consumer_request(_handle, channel, payload.Length == 0 ? null : p,
                    (UIntPtr)payload.Length, &reply);
            declined = 0;
            if (status != KerygmaNative.Ok) return null;
            declined = reply.Declined;
            if (declined != 0) return null;
            return new ReadOnlySpan<byte>(reply.Data, (int)reply.Len).ToArray();
        }

        /// <summary>The next emit within the timeout as (channel, payload), or channel 0 if none came.</summary>
        public (uint channel, byte[] data, uint kind) Next(uint timeoutMs)
        {
            KerygmaNative.ConsumerEvent e;
            int got = KerygmaNative.kerygma_consumer_next_event(_handle, timeoutMs, &e);
            if (got != 1) return (0, null, 0);
            byte[] data = e.Kind == KerygmaNative.ConsumerEmit
                ? new ReadOnlySpan<byte>(e.Data, (int)e.Len).ToArray()
                : Array.Empty<byte>();
            return (e.Channel, data, e.Kind);
        }

        public void Dispose()
        {
            if (_handle == IntPtr.Zero) return;
            KerygmaNative.kerygma_consumer_free(_handle);
            _handle = IntPtr.Zero;
        }
    }
}
