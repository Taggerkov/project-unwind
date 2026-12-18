using System;
using System.Globalization;
using System.Text;

namespace Kerygma
{
    /// <summary>
    /// The payload encodings a channel can declare. A declaration states one of them at the start
    /// of the channel's description, so a consumer reads the listing and knows how to decode.
    /// The protocol itself never inspects a payload.
    /// </summary>
    public static class KerygmaFormat
    {
        public const string Float32 = "f32-le";
        public const string Float64 = "f64-le";
        public const string Int32 = "i32-le";
        public const string UInt32 = "u32-le";
        public const string Int64 = "i64-le";
        public const string Bool = "bool";
        public const string Utf8 = "utf8";
        public const string Bytes = "bytes";
        public const string Json = "json";

        private static readonly string[] All =
            { Float32, Float64, Int32, UInt32, Int64, Bool, Utf8, Bytes, Json };

        /// <summary>True if <paramref name="format"/> is one of the nine encodings.</summary>
        public static bool IsKnown(string format) => Array.IndexOf(All, format) >= 0;

        // Each writer returns the number of octets written, or -1 if the value does not fit the format.

        internal static int Write(string format, double value, ref byte[] buffer)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return -1;
            if (format == Float32)
            {
                if (Math.Abs(value) > float.MaxValue) return -1;
                return Put32(BitConverter.SingleToInt32Bits((float)value), ref buffer);
            }
            if (format == Float64) return Put64(BitConverter.DoubleToInt64Bits(value), ref buffer);
            return -1;
        }

        internal static int Write(string format, long value, ref byte[] buffer)
        {
            if (format == Int64) return Put64(value, ref buffer);
            if (format == Int32 && value >= int.MinValue && value <= int.MaxValue)
                return Put32((int)value, ref buffer);
            if (format == UInt32 && value >= 0 && value <= uint.MaxValue)
                return Put32(unchecked((int)(uint)value), ref buffer);
            return -1;
        }

        internal static int Write(string format, bool value, ref byte[] buffer)
        {
            if (format != Bool) return -1;
            Ensure(ref buffer, 1);
            buffer[0] = value ? (byte)1 : (byte)0;
            return 1;
        }

        internal static int Write(string format, string value, ref byte[] buffer)
        {
            if (value == null || (format != Utf8 && format != Json)) return -1;
            int n = Encoding.UTF8.GetByteCount(value);
            Ensure(ref buffer, n);
            return Encoding.UTF8.GetBytes(value, 0, value.Length, buffer, 0);
        }

        internal static int Write(string format, ReadOnlySpan<byte> value, ref byte[] buffer)
        {
            if (format != Bytes) return -1;
            Ensure(ref buffer, value.Length);
            value.CopyTo(buffer);
            return value.Length;
        }

        /// <summary>Renders a payload for a person, by the channel's encoding. Used by the editor window.</summary>
        public static string Describe(string format, ReadOnlySpan<byte> data)
        {
            switch (format)
            {
                case Float32 when data.Length == 4:
                    return BitConverter.Int32BitsToSingle(Get32(data)).ToString("0.###", CultureInfo.InvariantCulture);
                case Float64 when data.Length == 8:
                    return BitConverter.Int64BitsToDouble(Get64(data)).ToString("0.###", CultureInfo.InvariantCulture);
                case Int32 when data.Length == 4:
                    return Get32(data).ToString(CultureInfo.InvariantCulture);
                case UInt32 when data.Length == 4:
                    return unchecked((uint)Get32(data)).ToString(CultureInfo.InvariantCulture);
                case Int64 when data.Length == 8:
                    return Get64(data).ToString(CultureInfo.InvariantCulture);
                case Bool when data.Length == 1:
                    return data[0] != 0 ? "true" : "false";
                case Utf8:
                case Json:
                    return Encoding.UTF8.GetString(data);
                default:
                    return data.Length + " octets";
            }
        }

        private static int Put32(int v, ref byte[] buffer)
        {
            Ensure(ref buffer, 4);
            buffer[0] = (byte)v;
            buffer[1] = (byte)(v >> 8);
            buffer[2] = (byte)(v >> 16);
            buffer[3] = (byte)(v >> 24);
            return 4;
        }

        private static int Put64(long v, ref byte[] buffer)
        {
            Ensure(ref buffer, 8);
            for (int i = 0; i < 8; i++) buffer[i] = (byte)(v >> (8 * i));
            return 8;
        }

        private static int Get32(ReadOnlySpan<byte> d) => d[0] | d[1] << 8 | d[2] << 16 | d[3] << 24;

        private static long Get64(ReadOnlySpan<byte> d)
        {
            long v = 0;
            for (int i = 7; i >= 0; i--) v = v << 8 | d[i];
            return v;
        }

        private static void Ensure(ref byte[] buffer, int size)
        {
            if (buffer.Length >= size) return;
            int grown = Math.Max(size, buffer.Length * 2);
            buffer = new byte[grown];
        }
    }

    /// <summary>
    /// A small writer for flat JSON objects, for event payloads. One instance is reused: call
    /// <see cref="Begin"/>, add fields, then pass <see cref="End"/> to an emit.
    /// </summary>
    public sealed class KerygmaJson
    {
        private readonly StringBuilder _text = new StringBuilder(128);
        private bool _first;

        /// <summary>Starts a new object, discarding the previous one.</summary>
        public KerygmaJson Begin()
        {
            _text.Clear().Append('{');
            _first = true;
            return this;
        }

        public KerygmaJson Field(string name, string value)
        {
            Name(name);
            if (value == null) _text.Append("null");
            else Quote(value);
            return this;
        }

        public KerygmaJson Field(string name, long value)
        {
            Name(name);
            _text.Append(value.ToString(CultureInfo.InvariantCulture));
            return this;
        }

        public KerygmaJson Field(string name, double value)
        {
            Name(name);
            if (double.IsNaN(value) || double.IsInfinity(value)) _text.Append("null");
            else _text.Append(value.ToString("R", CultureInfo.InvariantCulture));
            return this;
        }

        public KerygmaJson Field(string name, bool value)
        {
            Name(name);
            _text.Append(value ? "true" : "false");
            return this;
        }

        /// <summary>Closes the object and returns its text.</summary>
        public string End() => _text.Append('}').ToString();

        private void Name(string name)
        {
            if (!_first) _text.Append(',');
            _first = false;
            Quote(name);
            _text.Append(':');
        }

        private void Quote(string s)
        {
            _text.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': _text.Append("\\\""); break;
                    case '\\': _text.Append("\\\\"); break;
                    case '\n': _text.Append("\\n"); break;
                    case '\r': _text.Append("\\r"); break;
                    case '\t': _text.Append("\\t"); break;
                    default:
                        if (c < 0x20) _text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else _text.Append(c);
                        break;
                }
            }
            _text.Append('"');
        }
    }
}
