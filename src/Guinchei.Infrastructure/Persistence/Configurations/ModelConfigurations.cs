using Guinchei.Domain.Devices;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Pricing;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Riders;
using Guinchei.Domain.Rides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Guinchei.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(entity => entity.Id);

        builder.Ignore(entity => entity.DomainEvents);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired();
        builder.Property(entity => entity.Phone).HasColumnName("phone").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.Email).HasColumnName("email").HasMaxLength(120);
        builder.Property(entity => entity.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => entity.Phone).IsUnique();
        builder.HasIndex(entity => entity.Email).IsUnique();
    }
}

public sealed class AccountRoleConfiguration : IEntityTypeConfiguration<AccountRole>
{
    public void Configure(EntityTypeBuilder<AccountRole> builder)
    {
        builder.ToTable("account_roles");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.AccountId).HasColumnName("account_id");
        builder.Property(entity => entity.Role).HasColumnName("role").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => new { entity.AccountId, entity.Role }).IsUnique();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RiderConfiguration : IEntityTypeConfiguration<Rider>
{
    public void Configure(EntityTypeBuilder<Rider> builder)
    {
        builder.ToTable("riders");
        builder.HasKey(entity => entity.AccountId);

        builder.Ignore(entity => entity.DomainEvents);

        builder.Property(entity => entity.AccountId).HasColumnName("account_id");
        builder.Property(entity => entity.DefaultRegionId).HasColumnName("default_region_id");
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(entity => entity.DefaultRegionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("drivers");
        builder.HasKey(entity => entity.AccountId);

        builder.Property(entity => entity.AccountId).HasColumnName("account_id");
        builder.Property(entity => entity.ApprovalStatus).HasColumnName("approval_status").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.IsOnline).HasColumnName("is_online").IsRequired();
        builder.Property(entity => entity.ServiceRadiusKm).HasColumnName("service_radius_km").HasColumnType("numeric(8,2)").IsRequired();
        builder.Property(entity => entity.AvgRating).HasColumnName("avg_rating").HasColumnType("numeric(4,2)").IsRequired();
        builder.Property(entity => entity.RatingCount).HasColumnName("rating_count").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class DriverVehicleConfiguration : IEntityTypeConfiguration<DriverVehicle>
{
    public void Configure(EntityTypeBuilder<DriverVehicle> builder)
    {
        builder.ToTable("driver_vehicles");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.DriverAccountId).HasColumnName("driver_account_id");
        builder.Property(entity => entity.TowServiceTypeId).HasColumnName("tow_service_type_id");
        builder.Property(entity => entity.Plate).HasColumnName("plate").HasMaxLength(16).IsRequired();
        builder.Property(entity => entity.Model).HasColumnName("model").HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.IsPrimary).HasColumnName("is_primary").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => new { entity.DriverAccountId, entity.Plate }).IsUnique();

        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(entity => entity.DriverAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TowServiceType>()
            .WithMany()
            .HasForeignKey(entity => entity.TowServiceTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DriverDocumentConfiguration : IEntityTypeConfiguration<DriverDocument>
{
    public void Configure(EntityTypeBuilder<DriverDocument> builder)
    {
        builder.ToTable("driver_documents");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.DriverAccountId).HasColumnName("driver_account_id");
        builder.Property(entity => entity.DocumentType).HasColumnName("document_type").HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.Url).HasColumnName("url").HasMaxLength(500).IsRequired();
        builder.Property(entity => entity.IsVerified).HasColumnName("is_verified").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(entity => entity.DriverAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class DriverLocationConfiguration : IEntityTypeConfiguration<DriverLocation>
{
    public void Configure(EntityTypeBuilder<DriverLocation> builder)
    {
        builder.ToTable("driver_locations");
        builder.HasKey(entity => entity.DriverAccountId);

        builder.Property(entity => entity.DriverAccountId).HasColumnName("driver_account_id");
        builder.Property(entity => entity.LastPoint).HasColumnName("last_point").HasColumnType("geography(point,4326)").IsRequired();
        builder.Property(entity => entity.LastSeenAt).HasColumnName("last_seen_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => entity.LastPoint).HasMethod("GIST");
        builder.HasIndex(entity => entity.LastSeenAt).IsDescending(true);

        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(entity => entity.DriverAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.ToTable("regions");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.IsDefault).HasColumnName("is_default").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => entity.Code).IsUnique();
        builder.HasIndex(entity => entity.IsDefault).HasFilter("is_default = true").IsUnique();
    }
}

public sealed class TowServiceTypeConfiguration : IEntityTypeConfiguration<TowServiceType>
{
    public void Configure(EntityTypeBuilder<TowServiceType> builder)
    {
        builder.ToTable("tow_service_types");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(entity => entity.DefaultKmPerLiter).HasColumnName("default_km_per_liter").HasColumnType("numeric(8,3)").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => entity.Code).IsUnique();
    }
}

public sealed class FuelPriceConfiguration : IEntityTypeConfiguration<FuelPrice>
{
    public void Configure(EntityTypeBuilder<FuelPrice> builder)
    {
        builder.ToTable("fuel_prices");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RegionId).HasColumnName("region_id");
        builder.Property(entity => entity.FuelType).HasColumnName("fuel_type").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.PriceCentsPerLiter).HasColumnName("price_cents_per_liter").IsRequired();
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(entity => entity.Version).HasColumnName("version").IsRequired();
        builder.Property(entity => entity.EffectiveFrom).HasColumnName("effective_from").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.EffectiveTo).HasColumnName("effective_to").HasColumnType("timestamptz");

        builder.HasIndex(entity => new { entity.RegionId, entity.FuelType })
            .HasFilter("is_active = true")
            .IsUnique();

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(entity => entity.RegionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PricingRuleConfiguration : IEntityTypeConfiguration<PricingRule>
{
    public void Configure(EntityTypeBuilder<PricingRule> builder)
    {
        builder.ToTable("pricing_rules");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RegionId).HasColumnName("region_id");
        builder.Property(entity => entity.TowServiceTypeId).HasColumnName("tow_service_type_id");
        builder.Property(entity => entity.StrategyType).HasColumnName("strategy_type").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.StartFeeCents).HasColumnName("start_fee_cents").IsRequired();
        builder.Property(entity => entity.IncludedKm).HasColumnName("included_km").HasColumnType("numeric(8,2)").IsRequired();
        builder.Property(entity => entity.KmPerLiter).HasColumnName("km_per_liter").HasColumnType("numeric(8,3)").IsRequired();
        builder.Property(entity => entity.OperationalMultiplier).HasColumnName("operational_multiplier").HasColumnType("numeric(8,3)").IsRequired();
        builder.Property(entity => entity.FixedPerKmCents).HasColumnName("fixed_per_km_cents");
        builder.Property(entity => entity.MinTotalCents).HasColumnName("min_total_cents");
        builder.Property(entity => entity.MaxTotalCents).HasColumnName("max_total_cents");
        builder.Property(entity => entity.SurgeMin).HasColumnName("surge_min").HasColumnType("numeric(8,3)").IsRequired();
        builder.Property(entity => entity.SurgeMax).HasColumnName("surge_max").HasColumnType("numeric(8,3)").IsRequired();
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(entity => entity.Version).HasColumnName("version").IsRequired();
        builder.Property(entity => entity.EffectiveFrom).HasColumnName("effective_from").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.EffectiveTo).HasColumnName("effective_to").HasColumnType("timestamptz");

        builder.HasIndex(entity => new { entity.RegionId, entity.TowServiceTypeId })
            .HasFilter("is_active = true")
            .IsUnique();

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(entity => entity.RegionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TowServiceType>()
            .WithMany()
            .HasForeignKey(entity => entity.TowServiceTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PricingModifierConfiguration : IEntityTypeConfiguration<PricingModifier>
{
    public void Configure(EntityTypeBuilder<PricingModifier> builder)
    {
        builder.ToTable("pricing_modifiers");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RegionId).HasColumnName("region_id");
        builder.Property(entity => entity.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.Type).HasColumnName("type").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.AmountCents).HasColumnName("amount_cents");
        builder.Property(entity => entity.Percent).HasColumnName("percent").HasColumnType("numeric(8,3)");
        builder.Property(entity => entity.Priority).HasColumnName("priority").IsRequired();
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(entity => entity.EffectiveFrom).HasColumnName("effective_from").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.EffectiveTo).HasColumnName("effective_to").HasColumnType("timestamptz");

        builder.HasIndex(entity => new { entity.RegionId, entity.Code, entity.IsActive });

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(entity => entity.RegionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RideConfiguration : IEntityTypeConfiguration<Ride>
{
    public void Configure(EntityTypeBuilder<Ride> builder)
    {
        builder.ToTable("rides");
        builder.HasKey(entity => entity.Id);

        builder.Ignore(entity => entity.DomainEvents);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RiderAccountId).HasColumnName("rider_account_id").IsRequired();
        builder.Property(entity => entity.DriverAccountId).HasColumnName("driver_account_id");
        builder.Property(entity => entity.TowServiceTypeId).HasColumnName("tow_service_type_id").IsRequired();
        builder.Property(entity => entity.RegionId).HasColumnName("region_id");
        builder.Property(entity => entity.OriginPoint).HasColumnName("origin_point").HasColumnType("geography(point,4326)").IsRequired();
        builder.Property(entity => entity.DestinationPoint).HasColumnName("destination_point").HasColumnType("geography(point,4326)").IsRequired();
        builder.Property(entity => entity.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.EstimatedDistanceKm).HasColumnName("estimated_distance_km").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(entity => entity.EstimatedDurationMinutes).HasColumnName("estimated_duration_minutes").IsRequired();
        builder.Property(entity => entity.EstimatedPriceCents).HasColumnName("estimated_price_cents").IsRequired();
        builder.Property(entity => entity.PricingVersion).HasColumnName("pricing_version").IsRequired();
        builder.Property(entity => entity.PricingBreakdownJson).HasColumnName("pricing_breakdown").HasColumnType("jsonb").IsRequired();
        builder.Property(entity => entity.FinalPriceCents).HasColumnName("final_price_cents");
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.AcceptedAt).HasColumnName("accepted_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.OnTheWayAt).HasColumnName("on_the_way_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.ArrivedAt).HasColumnName("arrived_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.ServiceStartedAt).HasColumnName("service_started_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.FinishedAt).HasColumnName("finished_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.CanceledAt).HasColumnName("canceled_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.ExpiredAt).HasColumnName("expired_at").HasColumnType("timestamptz");
        builder.Property(entity => entity.CanceledByAccountId).HasColumnName("canceled_by_account_id");
        builder.Property(entity => entity.CancellationReason).HasColumnName("cancellation_reason").HasColumnType("text");

        builder.HasIndex(entity => entity.OriginPoint).HasMethod("GIST");
        builder.HasIndex(entity => new { entity.Status, entity.CreatedAt });

        builder.HasOne<Rider>()
            .WithMany()
            .HasForeignKey(entity => entity.RiderAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(entity => entity.DriverAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.CanceledByAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(entity => entity.RegionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<TowServiceType>()
            .WithMany()
            .HasForeignKey(entity => entity.TowServiceTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RideStatusHistoryConfiguration : IEntityTypeConfiguration<RideStatusHistory>
{
    public void Configure(EntityTypeBuilder<RideStatusHistory> builder)
    {
        builder.ToTable("ride_status_history");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RideId).HasColumnName("ride_id").IsRequired();
        builder.Property(entity => entity.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.Reason).HasColumnName("reason").HasColumnType("text");
        builder.Property(entity => entity.ChangedByAccountId).HasColumnName("changed_by_account_id");
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => new { entity.RideId, entity.CreatedAt });

        builder.HasOne<Ride>()
            .WithMany()
            .HasForeignKey(entity => entity.RideId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.ChangedByAccountId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class RideDispatchConfiguration : IEntityTypeConfiguration<RideDispatch>
{
    public void Configure(EntityTypeBuilder<RideDispatch> builder)
    {
        builder.ToTable("ride_dispatches");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RideId).HasColumnName("ride_id").IsRequired();
        builder.Property(entity => entity.AttemptNumber).HasColumnName("attempt_number").IsRequired();
        builder.Property(entity => entity.RadiusMeters).HasColumnName("radius_meters").IsRequired();
        builder.Property(entity => entity.IsCompleted).HasColumnName("is_completed").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.CompletedAt).HasColumnName("completed_at").HasColumnType("timestamptz");

        builder.HasIndex(entity => new { entity.RideId, entity.AttemptNumber }).IsUnique();

        builder.HasOne<Ride>()
            .WithMany()
            .HasForeignKey(entity => entity.RideId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RideDispatchTargetConfiguration : IEntityTypeConfiguration<RideDispatchTarget>
{
    public void Configure(EntityTypeBuilder<RideDispatchTarget> builder)
    {
        builder.ToTable("ride_dispatch_targets");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RideId).HasColumnName("ride_id").IsRequired();
        builder.Property(entity => entity.RideDispatchId).HasColumnName("ride_dispatch_id").IsRequired();
        builder.Property(entity => entity.DriverAccountId).HasColumnName("driver_account_id").IsRequired();
        builder.Property(entity => entity.DistanceMeters).HasColumnName("distance_meters").IsRequired();
        builder.Property(entity => entity.Status).HasColumnName("status").HasConversion<int>().IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.RespondedAt).HasColumnName("responded_at").HasColumnType("timestamptz");

        builder.HasIndex(entity => new { entity.RideId, entity.DriverAccountId }).IsUnique();
        builder.HasIndex(entity => entity.RideDispatchId);

        builder.HasOne<Ride>()
            .WithMany()
            .HasForeignKey(entity => entity.RideId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<RideDispatch>()
            .WithMany()
            .HasForeignKey(entity => entity.RideDispatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(entity => entity.DriverAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RidePaymentConfiguration : IEntityTypeConfiguration<RidePayment>
{
    public void Configure(EntityTypeBuilder<RidePayment> builder)
    {
        builder.ToTable("ride_payments");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RideId).HasColumnName("ride_id").IsRequired();
        builder.Property(entity => entity.Method)
            .HasColumnName("method")
            .HasMaxLength(32)
            .HasConversion(
                value => ToMethodDatabaseValue(value),
                value => FromMethodDatabaseValue(value))
            .IsRequired();
        builder.Property(entity => entity.AmountCents).HasColumnName("amount_cents").IsRequired();
        builder.Property(entity => entity.Status)
            .HasColumnName("status")
            .HasMaxLength(32)
            .HasConversion(
                value => ToStatusDatabaseValue(value),
                value => FromStatusDatabaseValue(value))
            .IsRequired();
        builder.Property(entity => entity.Notes).HasColumnName("notes").HasColumnType("text");
        builder.Property(entity => entity.EvidenceJson).HasColumnName("evidence_json").HasColumnType("jsonb");
        builder.Property(entity => entity.RegisteredByAccountId).HasColumnName("registered_by_account_id");
        builder.Property(entity => entity.ConfirmedByAccountId).HasColumnName("confirmed_by_account_id");
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.ConfirmedAt).HasColumnName("confirmed_at").HasColumnType("timestamptz");

        builder.HasIndex(entity => entity.RideId).IsUnique();

        builder.HasOne<Ride>()
            .WithMany()
            .HasForeignKey(entity => entity.RideId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.RegisteredByAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.ConfirmedByAccountId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static string ToMethodDatabaseValue(PaymentMethod method)
    {
        return method switch
        {
            PaymentMethod.Cash => "cash",
            PaymentMethod.Pix => "pix",
            PaymentMethod.CardExternal => "card_external",
            PaymentMethod.Other => "other",
            _ => throw new InvalidOperationException($"Unsupported payment method '{method}'.")
        };
    }

    private static PaymentMethod FromMethodDatabaseValue(string method)
    {
        return method switch
        {
            "cash" => PaymentMethod.Cash,
            "pix" => PaymentMethod.Pix,
            "card_external" => PaymentMethod.CardExternal,
            "other" => PaymentMethod.Other,
            _ => throw new InvalidOperationException($"Unsupported payment method value '{method}'.")
        };
    }

    private static string ToStatusDatabaseValue(PaymentStatus status)
    {
        return status switch
        {
            PaymentStatus.Declared => "declared",
            PaymentStatus.Confirmed => "confirmed",
            PaymentStatus.Disputed => "disputed",
            _ => throw new InvalidOperationException($"Unsupported payment status '{status}'.")
        };
    }

    private static PaymentStatus FromStatusDatabaseValue(string status)
    {
        return status switch
        {
            "declared" => PaymentStatus.Declared,
            "confirmed" => PaymentStatus.Confirmed,
            "disputed" => PaymentStatus.Disputed,
            _ => throw new InvalidOperationException($"Unsupported payment status value '{status}'.")
        };
    }
}

public sealed class RatingConfiguration : IEntityTypeConfiguration<Rating>
{
    public void Configure(EntityTypeBuilder<Rating> builder)
    {
        builder.ToTable("ratings");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.RideId).HasColumnName("ride_id").IsRequired();
        builder.Property(entity => entity.FromAccountId).HasColumnName("from_account_id").IsRequired();
        builder.Property(entity => entity.ToAccountId).HasColumnName("to_account_id").IsRequired();
        builder.Property(entity => entity.Score).HasColumnName("score").IsRequired();
        builder.Property(entity => entity.Comment).HasColumnName("comment").HasColumnType("text");
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => new { entity.RideId, entity.FromAccountId }).IsUnique();

        builder.HasOne<Ride>()
            .WithMany()
            .HasForeignKey(entity => entity.RideId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.FromAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.ToAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id");
        builder.Property(entity => entity.AccountId).HasColumnName("account_id").IsRequired();
        builder.Property(entity => entity.Platform).HasColumnName("platform").HasMaxLength(32).IsRequired();
        builder.Property(entity => entity.PushToken).HasColumnName("push_token").HasMaxLength(512).IsRequired();
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

        builder.HasIndex(entity => entity.AccountId);
        builder.HasIndex(entity => entity.PushToken).IsUnique();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entity => entity.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

