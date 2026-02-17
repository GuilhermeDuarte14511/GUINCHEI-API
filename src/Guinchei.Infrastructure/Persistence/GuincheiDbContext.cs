using Guinchei.Domain.Devices;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Pricing;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Riders;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Persistence;

public sealed class GuincheiDbContext : DbContext
{
    public GuincheiDbContext(DbContextOptions<GuincheiDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<AccountRole> AccountRoles => Set<AccountRole>();

    public DbSet<Rider> Riders => Set<Rider>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<DriverVehicle> DriverVehicles => Set<DriverVehicle>();

    public DbSet<DriverDocument> DriverDocuments => Set<DriverDocument>();

    public DbSet<DriverLocation> DriverLocations => Set<DriverLocation>();

    public DbSet<Region> Regions => Set<Region>();

    public DbSet<TowServiceType> TowServiceTypes => Set<TowServiceType>();

    public DbSet<FuelPrice> FuelPrices => Set<FuelPrice>();

    public DbSet<PricingRule> PricingRules => Set<PricingRule>();

    public DbSet<PricingModifier> PricingModifiers => Set<PricingModifier>();

    public DbSet<Ride> Rides => Set<Ride>();

    public DbSet<RideStatusHistory> RideStatusHistories => Set<RideStatusHistory>();

    public DbSet<RideDispatch> RideDispatches => Set<RideDispatch>();

    public DbSet<RideDispatchTarget> RideDispatchTargets => Set<RideDispatchTarget>();

    public DbSet<RidePayment> RidePayments => Set<RidePayment>();

    public DbSet<Rating> Ratings => Set<Rating>();

    public DbSet<Device> Devices => Set<Device>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GuincheiDbContext).Assembly);
        SeedData.Apply(modelBuilder);
    }
}
