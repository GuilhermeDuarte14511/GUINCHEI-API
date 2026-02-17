namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingModifiers;

public sealed record ListPricingModifiersQuery(Guid RegionId, bool IncludeInactive = false);
