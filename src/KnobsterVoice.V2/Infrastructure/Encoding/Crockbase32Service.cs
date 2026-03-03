using System.Text;
using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Infrastructure.Encoding;

public sealed class Crockbase32Service : IStringEncoder
{
    private const string Symbols = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    private static readonly sbyte[] ValueBySymbol =
    {
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
         0,  1,  2,  3,  4,  5,  6,  7,  8,  9, -1, -1, -1, -1, -1, -1,
        -1, 10, 11, 12, 13, 14, 15, 16, 17,  1, 18, 19,  1, 20, 21,  0,
        22, 23, 24, 25, 26, -1, 27, 28, 29, 30, 31, -1, -1, -1, -1, -1,
        -1, 10, 11, 12, 13, 14, 15, 16, 17,  1, 18, 19,  1, 20, 21,  0,
        22, 23, 24, 25, 26, -1, 27, 28, 29, 30, 31, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1
    };

    public string Encode(byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        var output = new StringBuilder();
        var offset = 0;
        var length = buffer.Length;

        ushort bb = 0;
        var bits = 0;
        for (; length > 0; offset++, length--)
        {
            EncodeByte(buffer[offset], ref bb, ref bits, output);
        }

        Flush(bb, bits, output);
        return output.ToString();
    }

    public byte[] Decode(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Length == 0)
        {
            return Array.Empty<byte>();
        }

        var si = 0;
        var hyphens = 0;
        int i;
        while ((i = input.IndexOf('-', si)) >= 0)
        {
            hyphens++;
            si = i + 1;
        }

        var buffer = new byte[(input.Length - hyphens) * 5 / 8];
        Decode(input, buffer);
        return buffer;
    }

    private static void EncodeByte(byte b, ref ushort bb, ref int bits, StringBuilder output)
    {
        bb |= (ushort)(b << (8 - bits));
        bits += 8;
        for (; bits >= 5; bb <<= 5, bits -= 5)
        {
            output.Append(Symbols[bb >> 11]);
        }
    }

    private static void Flush(ushort bb, int bits, StringBuilder output)
    {
        if (bits > 0)
        {
            output.Append(Symbols[bb >> 11]);
        }
    }

    private static void Decode(string input, byte[] buffer, int offset = 0)
    {
        ushort bb = 0;
        var bits = 0;
        foreach (var ch in input)
        {
            if (ch == '-')
            {
                continue;
            }

            var b = ValueBySymbol[ch];
            if (b < 0)
            {
                throw new FormatException($"'{ch}' is an invalid symbol.");
            }

            bb |= (ushort)((ushort)b << (11 - bits));
            bits += 5;
            for (; bits >= 8; bits -= 8, bb <<= 8)
            {
                buffer[offset++] = (byte)(bb >> 8);
            }
        }
    }
}
