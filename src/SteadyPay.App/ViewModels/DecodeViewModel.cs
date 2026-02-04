using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SteadyPay.App.Services;
using SteadyPay.Core.Iso8583;
using SteadyPay.Data.Repositories;

namespace SteadyPay.App.ViewModels;

public sealed partial class DecodeViewModel : ObservableObject
{
    private readonly ProfileRepository _profileRepo;
    private readonly Iso8583EngineService _engine;

    public DecodeViewModel(ProfileRepository profileRepo, Iso8583EngineService engine)
    {
        _profileRepo = profileRepo;
        _engine = engine;

        Profiles = new ObservableCollection<EdcProfile>(_profileRepo.GetProfiles());
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id.Equals("hpdhedc", StringComparison.OrdinalIgnoreCase)) ?? Profiles.FirstOrDefault();
    }

    public ObservableCollection<EdcProfile> Profiles { get; }

    [ObservableProperty]
    private EdcProfile? selectedProfile;

    [ObservableProperty]
    private bool hasLengthPrefix;

    [ObservableProperty]
    private bool hasHeader;

    [ObservableProperty]
    private bool inputIsHex = true;

    [ObservableProperty]
    private string rawMessage = string.Empty;

    public ObservableCollection<FieldValueRow> DecodedFields { get; } = new();

    [ObservableProperty]
    private string decodedMti = string.Empty;

    [ObservableProperty]
    private string decodedH1Hex = string.Empty;

    [ObservableProperty]
    private string decodedH2Hex = string.Empty;

    [ObservableProperty]
    private string decodedH3Hex = string.Empty;

    [ObservableProperty]
    private string error = string.Empty;

    [RelayCommand]
    private void Decode()
    {
        Error = string.Empty;
        DecodedFields.Clear();
        DecodedMti = string.Empty;
        DecodedH1Hex = string.Empty;
        DecodedH2Hex = string.Empty;
        DecodedH3Hex = string.Empty;

        try
        {
            if (SelectedProfile is null) throw new InvalidOperationException("No profile selected.");
            var (defs, packager) = _engine.GetEngine(SelectedProfile.Id);

            var bytes = InputIsHex ? ParseHex(RawMessage) : Encoding.ASCII.GetBytes(RawMessage ?? string.Empty);
            var (header, msg) = Iso8583EnvelopeCodec.Unpack(packager, bytes, HasHeader ? 5 : 0, HasLengthPrefix);

            if (header.Length == 5)
            {
                DecodedH1Hex = Iso8583Packager.ToHex(header.AsSpan(0, 1));
                DecodedH2Hex = Iso8583Packager.ToHex(header.AsSpan(1, 2));
                DecodedH3Hex = Iso8583Packager.ToHex(header.AsSpan(3, 2));
            }

            DecodedMti = msg.Mti;

            var defByField = defs.ToDictionary(d => d.FieldNumber);
            foreach (var kv in msg.Fields.OrderBy(k => k.Key))
            {
                if (kv.Key is < 1 or > 64) continue;
                if (!defByField.TryGetValue(kv.Key, out var def))
                    continue;
                var row = new FieldValueRow(def) { Value = kv.Value };
                DecodedFields.Add(row);
            }
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    private static byte[] ParseHex(string? hex)
    {
        hex ??= string.Empty;
        hex = new string(hex.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (hex.Length == 0) return Array.Empty<byte>();
        if (hex.Length % 2 != 0) throw new ArgumentException("Hex input must have an even length.");

        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = byte.Parse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return bytes;
    }
}
