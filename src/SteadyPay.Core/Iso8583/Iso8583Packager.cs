using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace SteadyPay.Core.Iso8583;

public sealed class Iso8583Packager
{
    private readonly IReadOnlyDictionary<int, FieldDefinition> _defs;

    public Iso8583Packager(IEnumerable<FieldDefinition> definitions)
    {
        _defs = definitions.ToDictionary(d => d.FieldNumber);
    }

    public byte[] Pack(Iso8583Message message, bool includeLengthPrefix = false)
    {
        if (string.IsNullOrWhiteSpace(message.Mti) || message.Mti.Length != 4)
            throw new ArgumentException("MTI must be exactly 4 characters.", nameof(message));

        var body = new List<byte>(512);
        body.AddRange(Encoding.ASCII.GetBytes(message.Mti));

        var fields = message.Fields.Keys.Where(k => k is >= 1 and <= 128).Distinct().OrderBy(k => k).ToArray();
        if (fields.Length == 0)
        {
            body.AddRange(new byte[8]);
            return includeLengthPrefix ? PrefixLength(body.ToArray()) : body.ToArray();
        }

        var hasSecondary = fields.Any(f => f > 64);
        var bitmapBytes = hasSecondary ? new byte[16] : new byte[8];
        if (hasSecondary) SetBit(bitmapBytes, 1);

        foreach (var f in fields)
        {
            if (f == 1) continue;
            SetBit(bitmapBytes, f);
        }

        body.AddRange(bitmapBytes);

        foreach (var fieldNumber in fields)
        {
            if (fieldNumber == 1) continue;
            if (!message.Fields.TryGetValue(fieldNumber, out var value)) continue;
            body.AddRange(EncodeField(fieldNumber, value));
        }

        var packed = body.ToArray();
        return includeLengthPrefix ? PrefixLength(packed) : packed;
    }

    public Iso8583Message Unpack(ReadOnlySpan<byte> payload, bool hasLengthPrefix = false)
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

        if (span.Length < 4 + 8) throw new ArgumentException("Message too short to read MTI and primary bitmap.");

        var mti = Encoding.ASCII.GetString(span[..4]);
        var offset = 4;

        var primary = span.Slice(offset, 8).ToArray();
        offset += 8;
        var hasSecondary = IsBitSet(primary, 1);
        var bitmap = new byte[hasSecondary ? 16 : 8];
        Array.Copy(primary, 0, bitmap, 0, 8);
        if (hasSecondary)
        {
            if (span.Length < offset + 8) throw new ArgumentException("Message too short to read secondary bitmap.");
            span.Slice(offset, 8).CopyTo(bitmap.AsSpan(8));
            offset += 8;
        }

        var msg = new Iso8583Message(mti);

        var maxField = hasSecondary ? 128 : 64;
        for (var field = 2; field <= maxField; field++)
        {
            if (!IsBitSet(bitmap, field)) continue;
            if (!_defs.TryGetValue(field, out var def))
                throw new KeyNotFoundException($"Missing definition for field {field}; cannot decode.");

            var (value, consumed) = DecodeField(def, span[offset..]);
            offset += consumed;
            msg.Fields[field] = value;
        }

        if (offset != span.Length)
            throw new ArgumentException($"Trailing bytes remain after decode: {span.Length - offset}.");

        return msg;
    }

    private byte[] EncodeField(int fieldNumber, string rawValue)
    {
        if (!_defs.TryGetValue(fieldNumber, out var def))
            throw new KeyNotFoundException($"Missing definition for field {fieldNumber}; cannot pack.");

        var valueBytes = EncodeValue(def, rawValue);

        if (def.LengthType == IsoFieldLengthType.Fixed)
        {
            if (def.Encoding == IsoFieldEncoding.Ascii)
            {
                if (valueBytes.Length > def.MaxLength)
                    throw new ArgumentException($"Field {fieldNumber} exceeds max length {def.MaxLength}.");
                var padded = ApplyPadding(def, Encoding.ASCII.GetString(valueBytes));
                var paddedBytes = Encoding.ASCII.GetBytes(padded);
                if (paddedBytes.Length != def.MaxLength)
                    throw new ArgumentException($"Field {fieldNumber} must be {def.MaxLength} chars after padding, got {paddedBytes.Length}.");
                return paddedBytes;
            }

            if (valueBytes.Length != def.MaxLength)
                throw new ArgumentException($"Field {fieldNumber} must be {def.MaxLength} bytes, got {valueBytes.Length} bytes.");
            return valueBytes;
        }

        var lenPrefixDigits = def.LengthType == IsoFieldLengthType.LLVAR ? 2 : 3;
        var lengthValue = def.Encoding == IsoFieldEncoding.HexBytes ? valueBytes.Length : (def.Encoding == IsoFieldEncoding.Bcd ? CountBcdDigits(rawValue) : valueBytes.Length);
        if (lengthValue > def.MaxLength)
            throw new ArgumentException($"Field {fieldNumber} exceeds max length {def.MaxLength}.");

        var prefix = lengthValue.ToString(CultureInfo.InvariantCulture).PadLeft(lenPrefixDigits, '0');
        var prefixBytes = Encoding.ASCII.GetBytes(prefix);

        var result = new byte[prefixBytes.Length + valueBytes.Length];
        Buffer.BlockCopy(prefixBytes, 0, result, 0, prefixBytes.Length);
        Buffer.BlockCopy(valueBytes, 0, result, prefixBytes.Length, valueBytes.Length);
        return result;
    }

    private static byte[] EncodeValue(FieldDefinition def, string rawValue)
    {
        rawValue ??= string.Empty;

        return def.Encoding switch
        {
            IsoFieldEncoding.Ascii => Encoding.ASCII.GetBytes(rawValue),
            IsoFieldEncoding.Bcd => EncodeBcd(rawValue),
            IsoFieldEncoding.HexBytes => ParseHex(rawValue),
            _ => throw new NotSupportedException($"Unsupported encoding: {def.Encoding}")
        };
    }

    private static (string value, int consumedBytes) DecodeField(FieldDefinition def, ReadOnlySpan<byte> span)
    {
        if (def.LengthType == IsoFieldLengthType.Fixed)
        {
            if (span.Length < def.MaxLength)
                throw new ArgumentException($"Not enough bytes to read fixed-length field {def.FieldNumber}.");
            var data = span[..def.MaxLength];
            return (DecodeValue(def, data), def.MaxLength);
        }

        var lenDigits = def.LengthType == IsoFieldLengthType.LLVAR ? 2 : 3;
        if (span.Length < lenDigits)
            throw new ArgumentException($"Not enough bytes to read length prefix for field {def.FieldNumber}.");

        var lenStr = Encoding.ASCII.GetString(span[..lenDigits]);
        if (!int.TryParse(lenStr, NumberStyles.None, CultureInfo.InvariantCulture, out var len))
            throw new ArgumentException($"Field {def.FieldNumber} length prefix is not numeric: {lenStr}");

        if (len > def.MaxLength)
            throw new ArgumentException($"Field {def.FieldNumber} length {len} exceeds max length {def.MaxLength}.");

        var offset = lenDigits;

        if (def.Encoding == IsoFieldEncoding.Bcd)
        {
            var byteLen = (len + 1) / 2;
            if (span.Length < offset + byteLen)
                throw new ArgumentException($"Not enough bytes to read field {def.FieldNumber} data.");
            var data = span.Slice(offset, byteLen);
            return (DecodeBcd(data, len), offset + byteLen);
        }

        if (def.Encoding == IsoFieldEncoding.HexBytes)
        {
            if (span.Length < offset + len)
                throw new ArgumentException($"Not enough bytes to read field {def.FieldNumber} data.");
            var data = span.Slice(offset, len);
            return (ToHex(data), offset + len);
        }

        if (span.Length < offset + len)
            throw new ArgumentException($"Not enough bytes to read field {def.FieldNumber} data.");
        var ascii = span.Slice(offset, len);
        var v = Encoding.ASCII.GetString(ascii);
        return (v, offset + len);
    }

    private static string DecodeValue(FieldDefinition def, ReadOnlySpan<byte> data)
    {
        return def.Encoding switch
        {
            IsoFieldEncoding.Ascii => Encoding.ASCII.GetString(data).TrimEnd(' '),
            IsoFieldEncoding.Bcd => DecodeBcd(data, data.Length * 2),
            IsoFieldEncoding.HexBytes => ToHex(data),
            _ => throw new NotSupportedException($"Unsupported encoding: {def.Encoding}")
        };
    }

    private static string ApplyPadding(FieldDefinition def, string value)
    {
        if (def.Padding == IsoFieldPadding.None) return value;

        if (value.Length > def.MaxLength)
            throw new ArgumentException($"Field {def.FieldNumber} exceeds max length {def.MaxLength}.");

        return def.Padding switch
        {
            IsoFieldPadding.Left => value.PadLeft(def.MaxLength, def.PadChar),
            IsoFieldPadding.Right => value.PadRight(def.MaxLength, def.PadChar),
            _ => value
        };
    }

    private static void SetBit(byte[] bitmap, int fieldNumber)
    {
        if (fieldNumber is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(fieldNumber));
        var bitIndex = fieldNumber - 1;
        var byteIndex = bitIndex / 8;
        var bitInByte = bitIndex % 8;
        bitmap[byteIndex] |= (byte)(1 << (7 - bitInByte));
    }

    private static bool IsBitSet(byte[] bitmap, int fieldNumber)
    {
        if (fieldNumber is < 1 or > 128) return false;
        var bitIndex = fieldNumber - 1;
        var byteIndex = bitIndex / 8;
        var bitInByte = bitIndex % 8;
        return (bitmap[byteIndex] & (1 << (7 - bitInByte))) != 0;
    }

    private static byte[] PrefixLength(byte[] body)
    {
        if (body.Length > ushort.MaxValue) throw new ArgumentException("Message too long for 2-byte length prefix.");
        var result = new byte[2 + body.Length];
        BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(0, 2), (ushort)body.Length);
        Buffer.BlockCopy(body, 0, result, 2, body.Length);
        return result;
    }

    private static byte[] EncodeBcd(string digits)
    {
        digits ??= string.Empty;
        if (digits.Any(c => c is < '0' or > '9'))
            throw new ArgumentException("BCD encoding supports digits 0-9 only.");

        if (digits.Length == 0) return Array.Empty<byte>();

        var padded = digits.Length % 2 == 0 ? digits : "0" + digits;
        var bytes = new byte[padded.Length / 2];
        for (var i = 0; i < padded.Length; i += 2)
        {
            var high = padded[i] - '0';
            var low = padded[i + 1] - '0';
            bytes[i / 2] = (byte)((high << 4) | low);
        }
        return bytes;
    }

    private static string DecodeBcd(ReadOnlySpan<byte> data, int digitCount)
    {
        var sb = new StringBuilder(digitCount);
        for (var i = 0; i < data.Length; i++)
        {
            var b = data[i];
            sb.Append((char)('0' + ((b >> 4) & 0x0F)));
            if (sb.Length == digitCount) break;
            sb.Append((char)('0' + (b & 0x0F)));
            if (sb.Length == digitCount) break;
        }
        var s = sb.ToString();
        if (s.Length > digitCount) s = s[..digitCount];
        return s;
    }

    private static int CountBcdDigits(string digits)
    {
        digits ??= string.Empty;
        return digits.Length;
    }

    private static byte[] ParseHex(string hex)
    {
        hex ??= string.Empty;
        hex = new string(hex.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (hex.Length == 0) return Array.Empty<byte>();
        if (hex.Length % 2 != 0) throw new ArgumentException("Hex string must have an even length.");

        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = byte.Parse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return bytes;
    }

    public static string ToHex(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0) return string.Empty;
        var sb = new StringBuilder(data.Length * 2);
        for (var i = 0; i < data.Length; i++)
            sb.Append(data[i].ToString("X2", CultureInfo.InvariantCulture));
        return sb.ToString();
    }
}
