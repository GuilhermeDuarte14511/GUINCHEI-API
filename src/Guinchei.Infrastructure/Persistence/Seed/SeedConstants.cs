namespace Guinchei.Infrastructure.Persistence.Seed;

public static class SeedConstants
{
    public static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly Guid DefaultRegionId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static readonly Guid TowServiceLeveId = Guid.Parse("22222222-2222-2222-2222-222222222221");
    public static readonly Guid TowServiceSuvId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid TowServicePesadoId = Guid.Parse("22222222-2222-2222-2222-222222222223");
    public static readonly Guid TowServiceMotoId = Guid.Parse("22222222-2222-2222-2222-222222222224");
    public static readonly Guid TowServiceMunckId = Guid.Parse("22222222-2222-2222-2222-222222222225");

    public static readonly Guid RiderAccountId = Guid.Parse("33333333-3333-3333-3333-333333333331");
    public static readonly Guid DriverOneAccountId = Guid.Parse("33333333-3333-3333-3333-333333333332");
    public static readonly Guid DriverTwoAccountId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid AdminAccountId = Guid.Parse("33333333-3333-3333-3333-333333333334");

    public static readonly Guid RiderRoleId = Guid.Parse("77777777-7777-7777-7777-777777777771");
    public static readonly Guid DriverOneRoleId = Guid.Parse("77777777-7777-7777-7777-777777777772");
    public static readonly Guid DriverTwoRoleId = Guid.Parse("77777777-7777-7777-7777-777777777773");
    public static readonly Guid AdminRoleId = Guid.Parse("77777777-7777-7777-7777-777777777774");

    public static readonly Guid FuelPriceDieselS10Id = Guid.Parse("44444444-4444-4444-4444-444444444441");

    public static readonly Guid PricingRuleLeveId = Guid.Parse("55555555-5555-5555-5555-555555555551");
    public static readonly Guid PricingRuleSuvId = Guid.Parse("55555555-5555-5555-5555-555555555552");
    public static readonly Guid PricingRulePesadoId = Guid.Parse("55555555-5555-5555-5555-555555555553");
    public static readonly Guid PricingRuleMotoId = Guid.Parse("55555555-5555-5555-5555-555555555554");
    public static readonly Guid PricingRuleMunckId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    public static readonly Guid ModifierNightId = Guid.Parse("66666666-6666-6666-6666-666666666661");
    public static readonly Guid ModifierWeekendId = Guid.Parse("66666666-6666-6666-6666-666666666662");

    public static readonly Guid DriverOneVehicleId = Guid.Parse("88888888-8888-8888-8888-888888888881");
    public static readonly Guid DriverTwoVehicleId = Guid.Parse("88888888-8888-8888-8888-888888888882");
}
