using SteadyPay.Core.Iso8583;
using Xunit;

namespace SteadyPay.Core.Tests;

public sealed class Iso8583PackagerTests
{
    [Fact]
    public void Pack_And_Unpack_Roundtrip_For_Ascii_Fixed_And_Var()
    {
        var defs = new[]
        {
            new FieldDefinition(3, "Processing Code", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new FieldDefinition(4, "Amount", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 12, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new FieldDefinition(11, "STAN", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new FieldDefinition(41, "TID", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 8, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new FieldDefinition(2, "PAN", IsoFieldDataType.Numeric, IsoFieldLengthType.LLVAR, 19, IsoFieldEncoding.Ascii, IsoFieldPadding.None, '0')
        };

        var packager = new Iso8583Packager(defs);
        var msg = new Iso8583Message("0200");
        msg.Fields[3] = "000000";
        msg.Fields[4] = "1";
        msg.Fields[11] = "123";
        msg.Fields[41] = "TERM1";
        msg.Fields[2] = "4111111111111111";

        var packed = packager.Pack(msg, includeLengthPrefix: true);
        var unpacked = packager.Unpack(packed, hasLengthPrefix: true);

        Assert.Equal("0200", unpacked.Mti);
        Assert.Equal("000000", unpacked.Fields[3]);
        Assert.Equal("000000000001", unpacked.Fields[4]);
        Assert.Equal("000123", unpacked.Fields[11]);
        Assert.Equal("TERM1", unpacked.Fields[41].Trim());
        Assert.Equal("4111111111111111", unpacked.Fields[2]);
    }
}

