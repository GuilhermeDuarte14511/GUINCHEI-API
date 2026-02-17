namespace Guinchei.Application.Pricing.Services;

public interface IPricingCalculator
{
    PriceBreakdown Calculate(PricingCalculationRequest request);
}

