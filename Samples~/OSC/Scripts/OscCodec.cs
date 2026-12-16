using System;
using System.Collections.Generic;
using System.Text;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Turns OSC messages into bytes and back (OSC 1.0). Values: int (i), float (f), string (s), true (T) and
    /// false (F). A bundle (#bundle) is opened and its messages are read; anything else in it is ignored.
    /// </summary>
    public static class OscCodec
    {
        public static byte[] Encode(OscMessage message) => Encode(message.Address, message.Arguments);

        public static byte[] Encode(string address, params object[] arguments)
        {
            arguments = arguments ?? new object[0];
            var bytes = new List<byte>(64);
            WriteString(bytes, address);

            var tags = new StringBuilder(",");
            foreach (object argument in arguments)
            {
                switch (argument)
                {
                    case int _: tags.Append('i'); break;
                    case float _: tags.Append('f'); break;
                    case string _: tags.Append('s'); break;
                    case bool b: tags.Append(b ? 'T' : 'F'); break;
                    default: throw new ArgumentException("OSC can carry int, float, string and bool - not " + (argument?.GetType().Name ?? "null") + ".");
                }
            }

            WriteString(bytes, tags.ToString());

            foreach (object argument in arguments)
            {
                switch (argument)
                {
                    case int i: WriteInt(bytes, i); break;
                    case float f: WriteInt(bytes, BitConverter.SingleToInt32Bits(f)); break;
                    case string s: WriteString(bytes, s); break;
                }
            }

            return bytes.ToArray();
        }

        /// <summary>Reads one datagram. Adds the messages it holds to <paramref name="into"/> and returns how many.</summary>
        public static int Decode(byte[] buffer, int length, List<OscMessage> into)
        {
            int before = into.Count;
            try
            {
                DecodePacket(buffer, 0, length, into);
            }
            catch (FormatException)
            {
                // Not OSC (or cut short): what was read before the problem stays, the rest is dropped.
            }

            return into.Count - before;
        }

        private static void DecodePacket(byte[] buffer, int start, int end, List<OscMessage> into)
        {
            if (end - start >= 8 && buffer[start] == '#')
            {
                int at = start;
                if (ReadString(buffer, ref at, end) != "#bundle") throw new FormatException();
                at += 8; // the time tag
                while (at + 4 <= end)
                {
                    int size = ReadInt(buffer, ref at, end);
                    if (size < 0 || at + size > end) throw new FormatException();
                    DecodePacket(buffer, at, at + size, into);
                    at += size;
                }

                return;
            }

            int position = start;
            string address = ReadString(buffer, ref position, end);
            if (address.Length == 0 || address[0] != '/') throw new FormatException();

            // A message without a type tag string is an old OSC 1.0 sender with no values.
            string tags = position < end ? ReadString(buffer, ref position, end) : ",";
            if (tags.Length == 0 || tags[0] != ',') throw new FormatException();

            var values = new List<object>(tags.Length - 1);
            for (int i = 1; i < tags.Length; i++)
            {
                switch (tags[i])
                {
                    case 'i': values.Add(ReadInt(buffer, ref position, end)); break;
                    case 'f': values.Add(BitConverter.Int32BitsToSingle(ReadInt(buffer, ref position, end))); break;
                    case 's': values.Add(ReadString(buffer, ref position, end)); break;
                    case 'T': values.Add(true); break;
                    case 'F': values.Add(false); break;
                    default: throw new FormatException(); // a type we don't carry: we can't tell how long it is
                }
            }

            into.Add(new OscMessage(address, values.ToArray()));
        }

        private static void WriteInt(List<byte> bytes, int value)
        {
            bytes.Add((byte)(value >> 24));
            bytes.Add((byte)(value >> 16));
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }

        // Text ends with at least one zero byte, then is padded with zeros to a multiple of 4 bytes.
        private static void WriteString(List<byte> bytes, string text)
        {
            byte[] encoded = Encoding.UTF8.GetBytes(text ?? string.Empty);
            bytes.AddRange(encoded);
            int padding = 4 - encoded.Length % 4;
            for (int i = 0; i < padding; i++) bytes.Add(0);
        }

        private static int ReadInt(byte[] buffer, ref int position, int end)
        {
            if (position + 4 > end) throw new FormatException();
            int value = (buffer[position] << 24) | (buffer[position + 1] << 16) | (buffer[position + 2] << 8) | buffer[position + 3];
            position += 4;
            return value;
        }

        private static string ReadString(byte[] buffer, ref int position, int end)
        {
            int stop = position;
            while (stop < end && buffer[stop] != 0) stop++;
            if (stop >= end) throw new FormatException();

            string text = Encoding.UTF8.GetString(buffer, position, stop - position);
            position += (stop - position) / 4 * 4 + 4;
            if (position > end) throw new FormatException();
            return text;
        }
    }
}
