using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Unwind.Tests
{
    // Test-only consumer. Connect, list and request on a worker while Unity services the host.
    static class TelemetryProbe
    {
        const string Library = "kerygma_c";

        [StructLayout(LayoutKind.Sequential)]
        struct Channel
        {
            public uint Id, Class;
            public IntPtr Name, Description;
            public UIntPtr Length;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Reply
        {
            public ushort Declined;
            public IntPtr Data;
            public UIntPtr Length;
        }

        [DllImport(Library)] static extern int kerygma_consumer_connect(string endpoint, IntPtr options, out IntPtr consumer);
        [DllImport(Library)] static extern int kerygma_consumer_list(IntPtr consumer, out IntPtr listing);
        [DllImport(Library)] static extern UIntPtr kerygma_listing_len(IntPtr listing);
        [DllImport(Library)] static extern int kerygma_listing_channel(IntPtr listing, UIntPtr index, out Channel item);
        [DllImport(Library)] static extern void kerygma_listing_free(IntPtr listing);
        [DllImport(Library)] static extern int kerygma_consumer_request(IntPtr consumer, uint id, IntPtr data, UIntPtr size, out Reply reply);
        [DllImport(Library)] static extern void kerygma_consumer_free(IntPtr consumer);

        static void Check(int status)
        {
            if (status != 0) throw new InvalidOperationException($"Kerygma consumer status {status}");
        }

        public static Dictionary<string, byte[]> Read(string endpoint, string[] keys)
        {
            var values = new Dictionary<string, byte[]>();
            Check(kerygma_consumer_connect(endpoint, IntPtr.Zero, out var consumer));
            try
            {
                Check(kerygma_consumer_list(consumer, out var listing));
                try
                {
                    int count = (int)kerygma_listing_len(listing);
                    for (int i = 0; i < count; i++)
                    {
                        Check(kerygma_listing_channel(listing, (UIntPtr)i, out var item));
                        var key = Marshal.PtrToStringUTF8(item.Name);
                        if (Array.IndexOf(keys, key) < 0) continue;
                        Check(kerygma_consumer_request(consumer, item.Id, IntPtr.Zero, UIntPtr.Zero, out var reply));
                        if (reply.Declined != 0) values.Add(key, null);
                        else
                        {
                            var bytes = new byte[(int)reply.Length];
                            Marshal.Copy(reply.Data, bytes, 0, bytes.Length);
                            values.Add(key, bytes);
                        }
                    }
                }
                finally { kerygma_listing_free(listing); }
            }
            finally { kerygma_consumer_free(consumer); }
            return values;
        }
    }
}
