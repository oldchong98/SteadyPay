namespace SteadyPay.Core.Iso8583;

public enum IsoFieldDataType
{
    Numeric = 0,
    Alpha = 1,
    Alphanumeric = 2,
    Binary = 3
}

public enum IsoFieldLengthType
{
    Fixed = 0,
    LLVAR = 2,
    LLLVAR = 3
}

public enum IsoFieldEncoding
{
    Ascii = 0,
    Bcd = 1,
    HexBytes = 2
}

public enum IsoFieldPadding
{
    None = 0,
    Left = 1,
    Right = 2
}

