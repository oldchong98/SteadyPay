using SteadyPay.Data.Storage;

namespace SteadyPay.Data.Repositories;

public sealed record EdcProfile(string Id, string Name, string? Description);

public sealed class ProfileRepository
{
    private readonly IsoProfileStore _store;

    public ProfileRepository(IsoProfileStore store)
    {
        _store = store;
    }

    public IReadOnlyList<EdcProfile> GetProfiles()
    {
        return _store.LoadAll()
            .Select(p => new EdcProfile(p.Id, p.Name, p.Description))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
