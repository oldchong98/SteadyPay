using SteadyPay.Core.Iso8583;
using SteadyPay.Data.Storage;

namespace SteadyPay.Data.Repositories;

public sealed class FieldDefinitionRepository
{
    private readonly IsoProfileStore _store;

    public FieldDefinitionRepository(IsoProfileStore store)
    {
        _store = store;
    }

    public IReadOnlyList<FieldDefinition> GetDefinitions(string profileId)
    {
        var profile = _store.LoadAll().FirstOrDefault(p => p.Id.Equals(profileId, StringComparison.OrdinalIgnoreCase));
        return profile?.Fields?.OrderBy(f => f.FieldNumber).ToArray() ?? Array.Empty<FieldDefinition>();
    }
}
