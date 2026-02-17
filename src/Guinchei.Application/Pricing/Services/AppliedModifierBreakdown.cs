using Guinchei.Domain.Pricing;

namespace Guinchei.Application.Pricing.Services;

public sealed record AppliedModifierBreakdown(
    string Code,
    ModifierType Type,
    int Priority,
    long DeltaCents);

