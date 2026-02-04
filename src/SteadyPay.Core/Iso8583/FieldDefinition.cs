namespace SteadyPay.Core.Iso8583;

public sealed record FieldDefinition(
    int FieldNumber,
    string Name,
    IsoFieldDataType DataType,
    IsoFieldLengthType LengthType,
    int MaxLength,
    IsoFieldEncoding Encoding,
    IsoFieldPadding Padding,
    char PadChar
);

