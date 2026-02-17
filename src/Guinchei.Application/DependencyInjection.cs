using FluentValidation;
using Guinchei.Application.Admin.Pricing.Commands.CreatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.CreatePricingRule;
using Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.DeactivatePricingRule;
using Guinchei.Application.Admin.Pricing.Commands.UpdateFuelPrice;
using Guinchei.Application.Admin.Pricing.Commands.UpdatePricingModifier;
using Guinchei.Application.Admin.Pricing.Commands.UpdatePricingRule;
using Guinchei.Application.Admin.Pricing.Queries.ListFuelPrices;
using Guinchei.Application.Admin.Pricing.Queries.ListPricingModifiers;
using Guinchei.Application.Admin.Pricing.Queries.ListPricingRules;
using Guinchei.Application.Admin.Rides.Queries.ListActiveRides;
using Guinchei.Application.Accounts.Commands.RegisterAdminAccount;
using Guinchei.Application.Accounts.Commands.RegisterDriverAccount;
using Guinchei.Application.Accounts.Commands.RegisterRiderAccount;
using Guinchei.Application.Accounts.Commands.UpdateDriverApproval;
using Guinchei.Application.Accounts.Queries.GetAccountById;
using Guinchei.Application.Accounts.Services;
using Guinchei.Application.Dispatch;
using Guinchei.Application.Drivers.Commands.SetOffline;
using Guinchei.Application.Drivers.Commands.SetOnline;
using Guinchei.Application.Drivers.Commands.UpdateLocation;
using Guinchei.Application.Identity.Commands.IssueToken;
using Guinchei.Application.Payments.Commands.ConfirmRidePayment;
using Guinchei.Application.Payments.Commands.RegisterRidePayment;
using Guinchei.Application.Payments.Queries.GetRidePayment;
using Guinchei.Application.Pricing.Services;
using Guinchei.Application.Ratings.Commands.CreateRating;
using Guinchei.Application.Rides.Commands.AcceptRide;
using Guinchei.Application.Rides.Commands.CancelRide;
using Guinchei.Application.Rides.Commands.CreateRide;
using Guinchei.Application.Rides.Commands.DeclineRide;
using Guinchei.Application.Rides.Commands.EstimateRide;
using Guinchei.Application.Rides.Commands.UpdateRideStatus;
using Guinchei.Application.Rides.Queries.GetRideById;
using Microsoft.Extensions.DependencyInjection;

namespace Guinchei.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IPricingCalculator, PricingCalculator>();
        services.AddScoped<IAccountProvisioningService, AccountProvisioningService>();

        services.AddScoped<EstimateRideHandler>();
        services.AddScoped<CreateRideHandler>();
        services.AddScoped<AcceptRideHandler>();
        services.AddScoped<DeclineRideHandler>();
        services.AddScoped<UpdateRideStatusHandler>();
        services.AddScoped<CancelRideHandler>();
        services.AddScoped<GetRideByIdHandler>();

        services.AddScoped<SetOnlineHandler>();
        services.AddScoped<SetOfflineHandler>();
        services.AddScoped<UpdateLocationHandler>();

        services.AddScoped<RegisterRidePaymentHandler>();
        services.AddScoped<ConfirmRidePaymentHandler>();
        services.AddScoped<GetRidePaymentHandler>();
        services.AddScoped<CreateRatingHandler>();
        services.AddScoped<IssueTokenHandler>();

        services.AddScoped<RegisterRiderAccountHandler>();
        services.AddScoped<RegisterDriverAccountHandler>();
        services.AddScoped<RegisterAdminAccountHandler>();
        services.AddScoped<UpdateDriverApprovalHandler>();
        services.AddScoped<GetAccountByIdHandler>();

        services.AddScoped<CreatePricingRuleHandler>();
        services.AddScoped<UpdatePricingRuleHandler>();
        services.AddScoped<DeactivatePricingRuleHandler>();
        services.AddScoped<ListPricingRulesHandler>();

        services.AddScoped<CreatePricingModifierHandler>();
        services.AddScoped<UpdatePricingModifierHandler>();
        services.AddScoped<DeactivatePricingModifierHandler>();
        services.AddScoped<ListPricingModifiersHandler>();

        services.AddScoped<UpdateFuelPriceHandler>();
        services.AddScoped<ListFuelPricesHandler>();

        services.AddScoped<ListActiveRidesHandler>();

        services.AddScoped<IDispatchOrchestrator, DispatchOrchestrator>();

        return services;
    }
}
