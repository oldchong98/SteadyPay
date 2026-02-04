using SteadyPay.Core.Iso8583;

namespace SteadyPay.Data.Storage;

public sealed record EdcProfileDefinition(
    string Id,
    string Name,
    string? Description,
    List<FieldDefinition> Fields
);

