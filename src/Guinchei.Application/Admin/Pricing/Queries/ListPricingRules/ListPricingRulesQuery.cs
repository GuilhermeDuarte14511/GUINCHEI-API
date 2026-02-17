namespace Guinchei.Application.Admin.Pricing.Queries.ListPricingRules;

public sealed record ListPricingRulesQuery(
    Guid? RegionId,
    Guid? TowServiceTypeId,
    bool IncludeInactive = false);
