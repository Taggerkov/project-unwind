// The C interface of the reference implementation (kerygma.h), bound for P/Invoke.
// The library has no callbacks: the game queues output and polls events, so nothing here
// needs a reverse call into managed code, which keeps the layer valid under IL2CPP.
#if UNITY_EDITOR || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX
#define KERYGMA_NATIVE
#endif

using System;
using System.Runtime.InteropServices;

namespace Kerygma
{
    /// <summary>Status codes, constants and entry points of <c>libkerygma_c</c>.</summary>
    internal static unsafe class KerygmaNative
    {
        /// <summary>True where the native library is shipped: the editor and desktop players.</summary>
#if KERYGMA_NATIVE
        public static readonly bool Supported = true;
#else
        public static readonly bool Supported = false;
#endif

        public const int Ok = 0;
        public const int ErrInvalid = -1;
        public const int ErrSurface = -2;
        public const int ErrBinding = -3;
        public const int ErrNotPublic = -4;
        public const int ErrBusy = -5;
        public const int ErrClosed = -6;
        public const int ErrTooLarge = -7;
        public const int ErrMalformed = -8;
        public const int ErrIo = -9;
        public const int ErrBuffer = -10;
        public const int ErrPanic = -11;

        public const ushort DeclineFiltered = 2;

        public const uint ClassState = 1;
        public const uint ClassEvent = 2;

        public const uint HostConnected = 1;
        public const uint HostLabel = 2;
        public const uint HostRequest = 3;
        public const uint HostAnswerTooLarge = 4;
        public const uint HostDisconnected = 5;

        public const uint ConsumerEmit = 1;
        public const uint ConsumerLoss = 2;
        public const uint ConsumerClosed = 3;

        [StructLayout(LayoutKind.Sequential)]
        public struct HostOptions
        {
            public byte* RuntimeDir;
            public uint MaxConnections;
            public uint MaxFrame;
            public uint OutboundBudget;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HostEvent
        {
            public uint Kind;
            public ulong Consumer;
            public ulong Ticket;
            public uint Channel;
            public byte* Data;
            public UIntPtr Len;
            public byte* Id;
            public byte* Name;
            public uint Closure;
            public ushort Reason;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ConsumerOptions
        {
            public byte* RuntimeDir;
            public uint MaxFrame;
            public uint WelcomeDeadlineMs;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Reply
        {
            public ushort Declined;
            public byte* Data;
            public UIntPtr Len;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ConsumerEvent
        {
            public uint Kind;
            public uint Channel;
            public byte* Data;
            public UIntPtr Len;
            public uint Dropped;
            public uint Closure;
            public ushort Reason;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Channel
        {
            public uint Id;
            public uint Class;
            public byte* Name;
            public byte* Desc;
            public UIntPtr DescLen;
        }

        /// <summary>A short name for a status code, for diagnostics.</summary>
        public static string Describe(int status)
        {
            switch (status)
            {
                case Ok: return "ok";
                case ErrInvalid: return "invalid argument";
                case ErrSurface: return "the surface refused a declaration";
                case ErrBinding: return "the endpoint could not be placed, bound, reached or checked";
                case ErrNotPublic: return "the channel is not public";
                case ErrBusy: return "the host is at its connection cap";
                case ErrClosed: return "the connection has ended";
                case ErrTooLarge: return "the payload is above the peer's frame limit";
                case ErrMalformed: return "the listing did not read";
                case ErrIo: return "the stream failed";
                case ErrBuffer: return "the buffer is too small";
                case ErrPanic: return "the library failed inside";
                default: return "status " + status;
            }
        }

#if KERYGMA_NATIVE
        private const string Lib = "kerygma_c";
        private const CallingConvention Cc = CallingConvention.Cdecl;

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern IntPtr kerygma_surface_new(byte* id, byte* name);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_surface_declare(IntPtr surface, uint id, uint class_, byte* name,
            byte* desc, UIntPtr descLen);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_surface_public(IntPtr surface, uint* ids, UIntPtr count);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern void kerygma_surface_free(IntPtr surface);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_start(IntPtr surface, HostOptions* options, IntPtr* host);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern byte* kerygma_host_endpoint(IntPtr host);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_emit(IntPtr host, uint channel, byte* data, UIntPtr len);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_flush(IntPtr host);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_poll(IntPtr host, HostEvent* e);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_answer(IntPtr host, ulong consumer, ulong ticket, byte* data,
            UIntPtr len);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_host_decline(IntPtr host, ulong consumer, ulong ticket, ushort reason);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern void kerygma_host_free(IntPtr host);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_discover(byte* runtimeDir, byte* buf, UIntPtr cap, UIntPtr* len);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_consumer_connect(byte* endpoint, ConsumerOptions* options,
            IntPtr* consumer);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_consumer_label(IntPtr consumer, byte* id, byte* name);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_consumer_request(IntPtr consumer, uint channel, byte* data, UIntPtr len,
            Reply* reply);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_consumer_next_event(IntPtr consumer, uint timeoutMs, ConsumerEvent* e);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_consumer_list(IntPtr consumer, IntPtr* listing);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern void kerygma_consumer_free(IntPtr consumer);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern byte* kerygma_listing_host_id(IntPtr listing);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern byte* kerygma_listing_host_name(IntPtr listing);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern UIntPtr kerygma_listing_len(IntPtr listing);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern int kerygma_listing_channel(IntPtr listing, UIntPtr index, Channel* channel);

        [DllImport(Lib, CallingConvention = Cc)]
        public static extern void kerygma_listing_free(IntPtr listing);
#else
        // No library on this platform. A host never starts, so none of these is reached with a
        // live handle; they exist so that game code compiles unchanged for every target.
        public static IntPtr kerygma_surface_new(byte* id, byte* name) => IntPtr.Zero;
        public static int kerygma_surface_declare(IntPtr s, uint id, uint c, byte* n, byte* d, UIntPtr l) => ErrBinding;
        public static int kerygma_surface_public(IntPtr s, uint* ids, UIntPtr count) => ErrBinding;
        public static void kerygma_surface_free(IntPtr s) { }
        public static int kerygma_host_start(IntPtr s, HostOptions* o, IntPtr* h) => ErrBinding;
        public static byte* kerygma_host_endpoint(IntPtr h) => null;
        public static int kerygma_host_emit(IntPtr h, uint c, byte* d, UIntPtr l) => ErrClosed;
        public static int kerygma_host_flush(IntPtr h) => ErrClosed;
        public static int kerygma_host_poll(IntPtr h, HostEvent* e) => 0;
        public static int kerygma_host_answer(IntPtr h, ulong c, ulong t, byte* d, UIntPtr l) => ErrClosed;
        public static int kerygma_host_decline(IntPtr h, ulong c, ulong t, ushort r) => ErrClosed;
        public static void kerygma_host_free(IntPtr h) { }
        public static int kerygma_discover(byte* r, byte* b, UIntPtr c, UIntPtr* l) => ErrBinding;
        public static int kerygma_consumer_connect(byte* e, ConsumerOptions* o, IntPtr* c) => ErrBinding;
        public static int kerygma_consumer_label(IntPtr c, byte* id, byte* name) => ErrClosed;
        public static int kerygma_consumer_request(IntPtr c, uint ch, byte* d, UIntPtr l, Reply* r) => ErrClosed;
        public static int kerygma_consumer_next_event(IntPtr c, uint t, ConsumerEvent* e) => ErrClosed;
        public static int kerygma_consumer_list(IntPtr c, IntPtr* l) => ErrClosed;
        public static void kerygma_consumer_free(IntPtr c) { }
        public static byte* kerygma_listing_host_id(IntPtr l) => null;
        public static byte* kerygma_listing_host_name(IntPtr l) => null;
        public static UIntPtr kerygma_listing_len(IntPtr l) => UIntPtr.Zero;
        public static int kerygma_listing_channel(IntPtr l, UIntPtr i, Channel* c) => ErrInvalid;
        public static void kerygma_listing_free(IntPtr l) { }
#endif

        /// <summary>A NUL-terminated UTF-8 copy of a string, as the library expects.</summary>
        public static byte[] Z(string text)
        {
            int n = System.Text.Encoding.UTF8.GetByteCount(text);
            var bytes = new byte[n + 1];
            System.Text.Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
            return bytes;
        }

        /// <summary>Reads a NUL-terminated UTF-8 string the library lent.</summary>
        public static string Text(byte* p)
        {
            if (p == null) return "";
            int n = 0;
            while (p[n] != 0) n++;
            return System.Text.Encoding.UTF8.GetString(p, n);
        }
    }
}
