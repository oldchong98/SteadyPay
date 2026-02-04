using System.Text.Json;
using System.Text.Json.Serialization;
using SteadyPay.Core.Iso8583;

namespace SteadyPay.Data.Storage;

public sealed class IsoProfileStore
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions;

    public IsoProfileStore(string filePath)
    {
        _filePath = filePath;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };
    }

    public void EnsureSeeded()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath) ?? ".");

        if (!File.Exists(_filePath))
        {
            SaveAll(new List<EdcProfileDefinition> { CreateDefaultHpdh() });
            return;
        }

        try
        {
            _ = LoadAll();
        }
        catch
        {
            var backup = _filePath + ".broken-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            File.Copy(_filePath, backup, overwrite: true);
            SaveAll(new List<EdcProfileDefinition> { CreateDefaultHpdh() });
        }
    }

    public IReadOnlyList<EdcProfileDefinition> LoadAll()
    {
        if (!File.Exists(_filePath)) return Array.Empty<EdcProfileDefinition>();
        var json = File.ReadAllText(_filePath);
        var profiles = JsonSerializer.Deserialize<List<EdcProfileDefinition>>(json, _jsonOptions);
        return profiles ?? new List<EdcProfileDefinition>();
    }

    public void SaveAll(IReadOnlyList<EdcProfileDefinition> profiles)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath) ?? ".");
        var json = JsonSerializer.Serialize(profiles, _jsonOptions);
        File.WriteAllText(_filePath, json);
    }

    private static EdcProfileDefinition CreateDefaultHpdh()
    {
        var fields = new List<FieldDefinition>
        {
            new(2, "PAN", IsoFieldDataType.Numeric, IsoFieldLengthType.LLVAR, 19, IsoFieldEncoding.Ascii, IsoFieldPadding.None, '0'),
            new(3, "Processing Code", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(4, "Amount, Transaction", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 12, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(7, "Transmission Date & Time", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 10, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(11, "STAN", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(12, "Local Time", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(13, "Local Date", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 4, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(14, "Expiry Date", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 4, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(18, "Merchant Type", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 4, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(22, "POS Entry Mode", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 3, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(24, "NII", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 3, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(25, "POS Condition Code", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 2, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(35, "Track 2 Data", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLVAR, 37, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' '),
            new(37, "Retrieval Reference Number", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 12, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new(38, "Authorization ID Response", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 6, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new(39, "Response Code", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 2, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new(41, "Terminal ID", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 8, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new(42, "Merchant ID", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.Fixed, 15, IsoFieldEncoding.Ascii, IsoFieldPadding.Right, ' '),
            new(49, "Currency Code", IsoFieldDataType.Numeric, IsoFieldLengthType.Fixed, 3, IsoFieldEncoding.Ascii, IsoFieldPadding.Left, '0'),
            new(52, "PIN Data (HEX)", IsoFieldDataType.Binary, IsoFieldLengthType.Fixed, 8, IsoFieldEncoding.HexBytes, IsoFieldPadding.None, '0'),
            new(54, "Additional Amounts", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLLVAR, 120, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' '),
            new(55, "ICC Data (HEX)", IsoFieldDataType.Binary, IsoFieldLengthType.LLLVAR, 255, IsoFieldEncoding.HexBytes, IsoFieldPadding.None, '0'),
            new(60, "Reserved (Private)", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLLVAR, 999, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' '),
            new(61, "Reserved (Private)", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLLVAR, 999, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' '),
            new(62, "Reserved (Private)", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLLVAR, 999, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' '),
            new(63, "Reserved (Private)", IsoFieldDataType.Alphanumeric, IsoFieldLengthType.LLLVAR, 999, IsoFieldEncoding.Ascii, IsoFieldPadding.None, ' ')
        };

        return new EdcProfileDefinition("hpdhedc", "HPDH EDC", "Default ISO8583 field definitions for HPDH EDC", fields);
    }
}
