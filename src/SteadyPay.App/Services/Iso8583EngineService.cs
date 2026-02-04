using SteadyPay.Core.Iso8583;
using SteadyPay.Data.Repositories;

namespace SteadyPay.App.Services;

public sealed class Iso8583EngineService
{
    private readonly FieldDefinitionRepository _fieldRepo;
    private readonly Dictionary<string, (IReadOnlyList<FieldDefinition> defs, Iso8583Packager packager)> _cache = new(StringComparer.OrdinalIgnoreCase);

    public Iso8583EngineService(FieldDefinitionRepository fieldRepo)
    {
        _fieldRepo = fieldRepo;
    }

    public (IReadOnlyList<FieldDefinition> Definitions, Iso8583Packager Packager) GetEngine(string profileId)
    {
        if (_cache.TryGetValue(profileId, out var cached)) return (cached.defs, cached.packager);

        var defs = _fieldRepo.GetDefinitions(profileId);
        var packager = new Iso8583Packager(defs);
        _cache[profileId] = (defs, packager);
        return (defs, packager);
    }
}

