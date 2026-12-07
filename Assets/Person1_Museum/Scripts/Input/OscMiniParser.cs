using System;
using System.Collections.Generic;
using System.Text;

namespace GameMuseum.Person1.Input
{
    /// <summary>
    /// Minimal pure-C# OSC 1.0 packet and bundle parser supporting TUIO 1.1 UDP messages
    /// (/tuio/2Dobj and /tuio/2Dcur) without external DLL dependencies.
    /// </summary>
    public static class OscMiniParser
    {
        public readonly struct OscMessage
        {
            public readonly string Address;
            public readonly List<object> Arguments;

            public OscMessage(string address, List<object> arguments)
            {
                Address = address;
                Arguments = arguments;
            }
        }

        public static List<OscMessage> ParsePacket(byte[] data, int length)
        {
            var results = new List<OscMessage>();
            if (data == null || length <= 0)
                return results;

            ParseInternal(data, 0, length, results);
            return results;
        }

        private static void ParseInternal(byte[] data, int offset, int length, List<OscMessage> output)
        {
            if (offset + 4 > length)
                return;

            // OSC Bundle starts with "#bundle\0"
            if (length - offset >= 16 &&
                data[offset] == '#' && data[offset + 1] == 'b' && data[offset + 2] == 'u' &&
                data[offset + 3] == 'n' && data[offset + 4] == 'd' && data[offset + 5] == 'l' &&
                data[offset + 6] == 'e' && data[offset + 7] == 0)
            {
                int pos = offset + 16; // skip "#bundle\0" + 8-byte timetag
                while (pos + 4 <= length)
                {
                    int elementSize = ReadInt32BE(data, pos);
                    pos += 4;
                    if (elementSize <= 0 || pos + elementSize > length)
                        break;

                    ParseInternal(data, pos, pos + elementSize, output);
                    pos += elementSize;
                }
                return;
            }

            OscMessage? msg = ParseSingleMessage(data, offset, length);
            if (msg.HasValue)
                output.Add(msg.Value);
        }

        private static OscMessage? ParseSingleMessage(byte[] data, int offset, int end)
        {
            int pos = offset;
            string address = ReadOscString(data, ref pos, end);
            if (string.IsNullOrEmpty(address) || address[0] != '/')
                return null;

            string typeTags = ReadOscString(data, ref pos, end);
            if (string.IsNullOrEmpty(typeTags) || typeTags[0] != ',')
                return new OscMessage(address, new List<object>());

            var args = new List<object>(typeTags.Length - 1);
            for (int i = 1; i < typeTags.Length; i++)
            {
                char tag = typeTags[i];
                switch (tag)
                {
                    case 'i':
                        if (pos + 4 > end) return null;
                        args.Add(ReadInt32BE(data, pos));
                        pos += 4;
                        break;
                    case 'f':
                        if (pos + 4 > end) return null;
                        args.Add(ReadFloat32BE(data, pos));
                        pos += 4;
                        break;
                    case 's':
                        args.Add(ReadOscString(data, ref pos, end));
                        break;
                    case 'T':
                        args.Add(true);
                        break;
                    case 'F':
                        args.Add(false);
                        break;
                    default:
                        // Unsupported OSC tag; stop safely without crashing
                        return new OscMessage(address, args);
                }
            }

            return new OscMessage(address, args);
        }

        private static string ReadOscString(byte[] data, ref int pos, int end)
        {
            int start = pos;
            while (pos < end && data[pos] != 0)
                pos++;

            string value = Encoding.UTF8.GetString(data, start, pos - start);
            if (pos < end && data[pos] == 0)
                pos++;

            // Align to 4-byte boundary
            int mod = pos % 4;
            if (mod != 0)
                pos += 4 - mod;

            return value;
        }

        private static int ReadInt32BE(byte[] data, int pos)
        {
            return (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
        }

        private static float ReadFloat32BE(byte[] data, int pos)
        {
            byte[] buf = { data[pos + 3], data[pos + 2], data[pos + 1], data[pos] };
            return BitConverter.ToSingle(buf, 0);
        }
    }
}
