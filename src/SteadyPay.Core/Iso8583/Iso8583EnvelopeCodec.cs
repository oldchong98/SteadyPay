using System.Buffers.Binary;

namespace SteadyPay.Core.Iso8583;

public static class Iso8583EnvelopeCodec
{
    public static byte[] Pack(Iso8583Packager packager, Iso8583Message message, byte[]? header, bool includeLengthPrefix)
    {
        var iso = packager.Pack(message, includeLengthPrefix: false);
        var body = header is { Length: > 0 } ? Concat(header, iso) : iso;
        return includeLengthPrefix ? PrefixLength(body) : body;
    }

    public static (byte[] Header, Iso8583Message Message) Unpack(Iso8583Packager packager, ReadOnlySpan<byte> payload, int headerLength, bool hasLengthPrefix)
    {
        var span = payload;
        if (hasLengthPrefix)
        {
            if (span.Length < 2) throw new ArgumentException("Message too short to read 2-byte length prefix.");
            var declared = BinaryPrimitives.ReadUInt16BigEndian(span[..2]);
            span = span[2..];
            if (declared != span.Length)
                throw new ArgumentException($"Length prefix ({declared}) does not match actual payload length ({span.Length}).");
        }

        if (headerLength < 0) throw new ArgumentOutOfRangeException(nameof(headerLength));
        if (headerLength > 0)
        {
            if (span.Length < headerLength) throw new ArgumentException("Message too short to read header.");
            var header = span[..headerLength].ToArray();
            span = span[headerLength..];
            return (header, packager.Unpack(span, hasLengthPrefix: false));
        }

        return (Array.Empty<byte>(), packager.Unpack(span, hasLengthPrefix: false));
    }

    private static byte[] PrefixLength(byte[] body)
    {
        if (body.Length > ushort.MaxValue) throw new ArgumentException("Message too long for 2-byte length prefix.");
        var result = new byte[2 + body.Length];
        BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(0, 2), (ushort)body.Length);
        Buffer.BlockCopy(body, 0, result, 2, body.Length);
        return result;
    }

    private static byte[] Concat(byte[] a, byte[] b)
    {
        var result = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, result, 0, a.Length);
        Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
        return result;
    }
}

