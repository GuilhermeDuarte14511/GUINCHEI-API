using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;
using Guinchei.Domain.Pricing;
using Guinchei.Domain.Riders;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Guinchei.Infrastructure.Persistence.Seed;

public static class SeedData
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Region>().HasData(
            new
            {
                Id = SeedConstants.DefaultRegionId,
                Code = "SP_CAPITAL",
                Name = "Sao Paulo Capital",
                IsDefault = true,
                CreatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<TowServiceType>().HasData(
            new
            {
                Id = SeedConstants.TowServiceLeveId,
                Code = "LEVE",
                Name = "Guincho Leve",
                DefaultKmPerLiter = 5.8m,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.TowServiceSuvId,
                Code = "SUV",
                Name = "Guincho SUV",
                DefaultKmPerLiter = 5.1m,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.TowServicePesadoId,
                Code = "PESADO",
                Name = "Guincho Pesado",
                DefaultKmPerLiter = 3.4m,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.TowServiceMotoId,
                Code = "MOTO",
                Name = "Guincho Moto",
                DefaultKmPerLiter = 11.5m,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.TowServiceMunckId,
                Code = "MUNCK",
                Name = "Guincho Munck",
                DefaultKmPerLiter = 2.7m,
                CreatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<FuelPrice>().HasData(
            new
            {
                Id = SeedConstants.FuelPriceDieselS10Id,
                RegionId = SeedConstants.DefaultRegionId,
                FuelType = FuelType.DieselS10,
                PriceCentsPerLiter = 620L,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            });

        modelBuilder.Entity<PricingRule>().HasData(
            new
            {
                Id = SeedConstants.PricingRuleLeveId,
                RegionId = SeedConstants.DefaultRegionId,
                TowServiceTypeId = SeedConstants.TowServiceLeveId,
                StrategyType = PricingStrategyType.FuelBased,
                StartFeeCents = 15000L,
                IncludedKm = 8.0m,
                KmPerLiter = 5.8m,
                OperationalMultiplier = 1.9m,
                FixedPerKmCents = (long?)null,
                MinTotalCents = 25000L,
                MaxTotalCents = 350000L,
                SurgeMin = 1.0m,
                SurgeMax = 2.0m,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            },
            new
            {
                Id = SeedConstants.PricingRuleSuvId,
                RegionId = SeedConstants.DefaultRegionId,
                TowServiceTypeId = SeedConstants.TowServiceSuvId,
                StrategyType = PricingStrategyType.FuelBased,
                StartFeeCents = 17000L,
                IncludedKm = 8.0m,
                KmPerLiter = 5.1m,
                OperationalMultiplier = 2.0m,
                FixedPerKmCents = (long?)null,
                MinTotalCents = 28000L,
                MaxTotalCents = 390000L,
                SurgeMin = 1.0m,
                SurgeMax = 2.0m,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            },
            new
            {
                Id = SeedConstants.PricingRulePesadoId,
                RegionId = SeedConstants.DefaultRegionId,
                TowServiceTypeId = SeedConstants.TowServicePesadoId,
                StrategyType = PricingStrategyType.FuelBased,
                StartFeeCents = 23000L,
                IncludedKm = 6.0m,
                KmPerLiter = 3.4m,
                OperationalMultiplier = 2.4m,
                FixedPerKmCents = (long?)null,
                MinTotalCents = 35000L,
                MaxTotalCents = 590000L,
                SurgeMin = 1.0m,
                SurgeMax = 2.2m,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            },
            new
            {
                Id = SeedConstants.PricingRuleMotoId,
                RegionId = SeedConstants.DefaultRegionId,
                TowServiceTypeId = SeedConstants.TowServiceMotoId,
                StrategyType = PricingStrategyType.FuelBased,
                StartFeeCents = 10000L,
                IncludedKm = 10.0m,
                KmPerLiter = 11.5m,
                OperationalMultiplier = 1.6m,
                FixedPerKmCents = (long?)null,
                MinTotalCents = 17000L,
                MaxTotalCents = 190000L,
                SurgeMin = 1.0m,
                SurgeMax = 1.8m,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            },
            new
            {
                Id = SeedConstants.PricingRuleMunckId,
                RegionId = SeedConstants.DefaultRegionId,
                TowServiceTypeId = SeedConstants.TowServiceMunckId,
                StrategyType = PricingStrategyType.FuelBased,
                StartFeeCents = 29000L,
                IncludedKm = 5.0m,
                KmPerLiter = 2.7m,
                OperationalMultiplier = 2.6m,
                FixedPerKmCents = (long?)null,
                MinTotalCents = 50000L,
                MaxTotalCents = 800000L,
                SurgeMin = 1.0m,
                SurgeMax = 2.4m,
                IsActive = true,
                Version = 1,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            });

        modelBuilder.Entity<PricingModifier>().HasData(
            new
            {
                Id = SeedConstants.ModifierNightId,
                RegionId = SeedConstants.DefaultRegionId,
                Code = "NIGHT",
                Type = ModifierType.Percent,
                AmountCents = (long?)null,
                Percent = 15m,
                Priority = 10,
                IsActive = true,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            },
            new
            {
                Id = SeedConstants.ModifierWeekendId,
                RegionId = SeedConstants.DefaultRegionId,
                Code = "WEEKEND",
                Type = ModifierType.Percent,
                AmountCents = (long?)null,
                Percent = 10m,
                Priority = 20,
                IsActive = true,
                EffectiveFrom = SeedConstants.SeededAt,
                EffectiveTo = (DateTimeOffset?)null
            });

        modelBuilder.Entity<Account>().HasData(
            new
            {
                Id = SeedConstants.RiderAccountId,
                FullName = "Rider Seed",
                Phone = "+5511999990001",
                Email = "rider@seed.local",
                Status = AccountStatus.Active,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.DriverOneAccountId,
                FullName = "Driver One",
                Phone = "+5511999990002",
                Email = "driver1@seed.local",
                Status = AccountStatus.Active,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.DriverTwoAccountId,
                FullName = "Driver Two",
                Phone = "+5511999990003",
                Email = "driver2@seed.local",
                Status = AccountStatus.Active,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.AdminAccountId,
                FullName = "Admin",
                Phone = "+5511999990004",
                Email = "admin@seed.local",
                Status = AccountStatus.Active,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<AccountRole>().HasData(
            new
            {
                Id = SeedConstants.RiderRoleId,
                AccountId = SeedConstants.RiderAccountId,
                Role = RoleNames.Rider,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.DriverOneRoleId,
                AccountId = SeedConstants.DriverOneAccountId,
                Role = RoleNames.Driver,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.DriverTwoRoleId,
                AccountId = SeedConstants.DriverTwoAccountId,
                Role = RoleNames.Driver,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.AdminRoleId,
                AccountId = SeedConstants.AdminAccountId,
                Role = RoleNames.Admin,
                CreatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<Rider>().HasData(
            new
            {
                AccountId = SeedConstants.RiderAccountId,
                DefaultRegionId = (Guid?)SeedConstants.DefaultRegionId,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<Driver>().HasData(
            new
            {
                AccountId = SeedConstants.DriverOneAccountId,
                ApprovalStatus = DriverApprovalStatus.Approved,
                IsOnline = true,
                ServiceRadiusKm = 15.0,
                AvgRating = 4.8m,
                RatingCount = 35,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            },
            new
            {
                AccountId = SeedConstants.DriverTwoAccountId,
                ApprovalStatus = DriverApprovalStatus.Approved,
                IsOnline = true,
                ServiceRadiusKm = 20.0,
                AvgRating = 4.6m,
                RatingCount = 20,
                CreatedAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<DriverVehicle>().HasData(
            new
            {
                Id = SeedConstants.DriverOneVehicleId,
                DriverAccountId = SeedConstants.DriverOneAccountId,
                TowServiceTypeId = SeedConstants.TowServiceLeveId,
                Plate = "ABC1D23",
                Model = "Iveco Daily Guincho",
                IsPrimary = true,
                CreatedAt = SeedConstants.SeededAt
            },
            new
            {
                Id = SeedConstants.DriverTwoVehicleId,
                DriverAccountId = SeedConstants.DriverTwoAccountId,
                TowServiceTypeId = SeedConstants.TowServiceSuvId,
                Plate = "XYZ9K88",
                Model = "Ford Ranger Guincho",
                IsPrimary = true,
                CreatedAt = SeedConstants.SeededAt
            });

        modelBuilder.Entity<DriverLocation>().HasData(
            new
            {
                DriverAccountId = SeedConstants.DriverOneAccountId,
                LastPoint = new Point(-46.633308, -23.55052) { SRID = 4326 },
                LastSeenAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            },
            new
            {
                DriverAccountId = SeedConstants.DriverTwoAccountId,
                LastPoint = new Point(-46.6501, -23.5628) { SRID = 4326 },
                LastSeenAt = SeedConstants.SeededAt,
                UpdatedAt = SeedConstants.SeededAt
            });
    }
}
