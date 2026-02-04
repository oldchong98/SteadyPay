using CommunityToolkit.Mvvm.ComponentModel;
using SteadyPay.Core.Iso8583;

namespace SteadyPay.App.ViewModels;

public sealed partial class FieldValueRow : ObservableObject
{
    public FieldValueRow(FieldDefinition def)
    {
        FieldNumber = def.FieldNumber;
        Name = def.Name;
        DataType = def.DataType;
        LengthType = def.LengthType;
        MaxLength = def.MaxLength;
        Encoding = def.Encoding;
    }

    public int FieldNumber { get; }
    public string Name { get; }
    public IsoFieldDataType DataType { get; }
    public IsoFieldLengthType LengthType { get; }
    public int MaxLength { get; }
    public IsoFieldEncoding Encoding { get; }

    [ObservableProperty]
    private string value = string.Empty;
}

