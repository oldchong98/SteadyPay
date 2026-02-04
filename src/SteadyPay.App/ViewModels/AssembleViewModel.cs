using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SteadyPay.App.Services;
using SteadyPay.Core.Iso8583;
using SteadyPay.Data.Repositories;

namespace SteadyPay.App.ViewModels;

public sealed partial class AssembleViewModel : ObservableObject
{
    private readonly ProfileRepository _profileRepo;
    private readonly Iso8583EngineService _engine;

    public AssembleViewModel(ProfileRepository profileRepo, Iso8583EngineService engine)
    {
        _profileRepo = profileRepo;
        _engine = engine;

        Profiles = new ObservableCollection<EdcProfile>(_profileRepo.GetProfiles());
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id.Equals("hpdhedc", StringComparison.OrdinalIgnoreCase)) ?? Profiles.FirstOrDefault();

        Mti = "0200";
        ReloadDefinitions();
    }

    public ObservableCollection<EdcProfile> Profiles { get; }

    [ObservableProperty]
    private EdcProfile? selectedProfile;

    partial void OnSelectedProfileChanged(EdcProfile? value)
    {
        ReloadDefinitions();
    }

    [ObservableProperty]
    private string mti = "0200";

    [ObservableProperty]
    private string h1Hex = string.Empty;

    [ObservableProperty]
    private string h2Hex = string.Empty;

    [ObservableProperty]
    private string h3Hex = string.Empty;

    [ObservableProperty]
    private string mtiError = string.Empty;

    [ObservableProperty]
    private string h1Error = string.Empty;

    [ObservableProperty]
    private string h2Error = string.Empty;

    [ObservableProperty]
    private string h3Error = string.Empty;

    [ObservableProperty]
    private bool includeLengthPrefix;

    public ObservableCollection<FieldValueRow> Fields { get; } = new();

    [ObservableProperty]
    private string packedHex = string.Empty;

    [ObservableProperty]
    private string packedAsciiPreview = string.Empty;

    [ObservableProperty]
    private string error = string.Empty;

    [RelayCommand]
    private void Pack()
    {
        Error = string.Empty;
        PackedHex = string.Empty;
        PackedAsciiPreview = string.Empty;

        try
        {
            if (SelectedProfile is null) throw new InvalidOperationException("No profile selected.");

            ValidateAll();
            if (HasAnyValidationError()) return;

            var (_, packager) = _engine.GetEngine(SelectedProfile.Id);
            var msg = new Iso8583Message(Mti.Trim());

            foreach (var row in Fields)
            {
                var v = (row.Value ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(v)) continue;
                msg.Fields[row.FieldNumber] = v;
            }

            var header = BuildHeaderIfEnabled();
            var bytes = Iso8583EnvelopeCodec.Pack(packager, msg, header, IncludeLengthPrefix);
            PackedHex = Iso8583Packager.ToHex(bytes);
            PackedAsciiPreview = ToAsciiPreview(bytes);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private void ClearValues()
    {
        foreach (var row in Fields)
            row.Value = string.Empty;

        PackedHex = string.Empty;
        PackedAsciiPreview = string.Empty;
        Error = string.Empty;
        MtiError = string.Empty;
        H1Error = string.Empty;
        H2Error = string.Empty;
        H3Error = string.Empty;
    }

    private void ReloadDefinitions()
    {
        Fields.Clear();
        PackedHex = string.Empty;
        PackedAsciiPreview = string.Empty;
        Error = string.Empty;
        MtiError = string.Empty;
        H1Error = string.Empty;
        H2Error = string.Empty;
        H3Error = string.Empty;

        if (SelectedProfile is null) return;
        var (defs, _) = _engine.GetEngine(SelectedProfile.Id);
        foreach (var d in defs.Where(d => d.FieldNumber is >= 1 and <= 64))
            Fields.Add(new FieldValueRow(d));
    }

    partial void OnMtiChanged(string value) => ValidateMti();

    partial void OnH1HexChanged(string value) => ValidateHeader();

    partial void OnH2HexChanged(string value) => ValidateHeader();

    partial void OnH3HexChanged(string value) => ValidateHeader();

    private void ValidateAll()
    {
        ValidateMti();
        ValidateHeader();
    }

    private void ValidateMti()
    {
        var v = (Mti ?? string.Empty).Trim();
        if (v.Length == 0)
        {
            MtiError = "Required";
            return;
        }
        if (v.Length != 4)
        {
            MtiError = "Must be 4 chars";
            return;
        }
        MtiError = string.Empty;
    }

    private void ValidateHeader()
    {
        var h1 = (H1Hex ?? string.Empty).Trim();
        var h2 = (H2Hex ?? string.Empty).Trim();
        var h3 = (H3Hex ?? string.Empty).Trim();

        var enabled = h1.Length > 0 || h2.Length > 0 || h3.Length > 0;
        if (!enabled)
        {
            H1Error = string.Empty;
            H2Error = string.Empty;
            H3Error = string.Empty;
            return;
        }

        H1Error = ValidateFixedHex(h1, expectedBytes: 1, "2 hex");
        H2Error = ValidateFixedHex(h2, expectedBytes: 2, "4 hex");
        H3Error = ValidateFixedHex(h3, expectedBytes: 2, "4 hex");
    }

    private static string ValidateFixedHex(string hex, int expectedBytes, string rule)
    {
        hex ??= string.Empty;
        hex = hex.Trim();
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hex = hex[2..];
        hex = new string(hex.Where(c => !char.IsWhiteSpace(c)).ToArray());

        var expectedChars = expectedBytes * 2;
        if (hex.Length != expectedChars)
            return $"Need {rule}";

        for (var i = 0; i < hex.Length; i++)
        {
            var c = hex[i];
            var isHex = (c is >= '0' and <= '9') || (c is >= 'a' and <= 'f') || (c is >= 'A' and <= 'F');
            if (!isHex) return "Invalid hex";
        }

        return string.Empty;
    }

    private bool HasAnyValidationError()
    {
        return !string.IsNullOrWhiteSpace(MtiError)
               || !string.IsNullOrWhiteSpace(H1Error)
               || !string.IsNullOrWhiteSpace(H2Error)
               || !string.IsNullOrWhiteSpace(H3Error);
    }

    private byte[]? BuildHeaderIfEnabled()
    {
        var enabled = !string.IsNullOrWhiteSpace(H1Hex)
                      || !string.IsNullOrWhiteSpace(H2Hex)
                      || !string.IsNullOrWhiteSpace(H3Hex);

        if (!enabled) return null;

        var h1 = ParseFixedHex(H1Hex, expectedBytes: 1);
        var h2 = ParseFixedHex(H2Hex, expectedBytes: 2);
        var h3 = ParseFixedHex(H3Hex, expectedBytes: 2);

        var header = new byte[1 + 2 + 2];
        Buffer.BlockCopy(h1, 0, header, 0, 1);
        Buffer.BlockCopy(h2, 0, header, 1, 2);
        Buffer.BlockCopy(h3, 0, header, 3, 2);
        return header;
    }

    private static byte[] ParseFixedHex(string? hex, int expectedBytes)
    {
        hex ??= string.Empty;
        hex = hex.Trim();
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hex = hex[2..];
        hex = new string(hex.Where(c => !char.IsWhiteSpace(c)).ToArray());

        var expectedChars = expectedBytes * 2;
        if (hex.Length != expectedChars)
            throw new ArgumentException("Invalid header hex length.");

        var bytes = new byte[expectedBytes];
        for (var i = 0; i < expectedBytes; i++)
            bytes[i] = byte.Parse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return bytes;
    }

    private static string ToAsciiPreview(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder(data.Length);
        for (var i = 0; i < data.Length; i++)
        {
            var b = data[i];
            sb.Append(b is >= 32 and <= 126 ? (char)b : '.');
        }
        return sb.ToString();
    }
}
