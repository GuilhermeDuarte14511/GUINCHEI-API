using Guinchei.Api.Contracts.Admin;
using Guinchei.Api.Contracts.Drivers;
using Guinchei.Api.Contracts.Rides;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Guinchei.Api.Swagger;

public sealed class RequestExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type == typeof(CreatePricingRuleRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["regionId"] = new OpenApiString("11111111-1111-1111-1111-111111111111"),
                ["towServiceTypeId"] = new OpenApiString("22222222-2222-2222-2222-222222222221"),
                ["strategyType"] = new OpenApiString("FuelBased"),
                ["startFeeCents"] = new OpenApiInteger(16000),
                ["includedKm"] = new OpenApiDouble(8.0),
                ["kmPerLiter"] = new OpenApiDouble(5.8),
                ["operationalMultiplier"] = new OpenApiDouble(1.95),
                ["fixedPerKmCents"] = new OpenApiNull(),
                ["minTotalCents"] = new OpenApiInteger(25000),
                ["maxTotalCents"] = new OpenApiInteger(350000),
                ["surgeMin"] = new OpenApiDouble(1.0),
                ["surgeMax"] = new OpenApiDouble(2.0)
            };

            return;
        }

        if (context.Type == typeof(CreatePricingModifierRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["regionId"] = new OpenApiString("11111111-1111-1111-1111-111111111111"),
                ["code"] = new OpenApiString("HARD_ACCESS"),
                ["type"] = new OpenApiString("Percent"),
                ["amountCents"] = new OpenApiNull(),
                ["percent"] = new OpenApiDouble(12.5),
                ["priority"] = new OpenApiInteger(30)
            };

            return;
        }

        if (context.Type == typeof(UpdateFuelPriceRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["regionId"] = new OpenApiString("11111111-1111-1111-1111-111111111111"),
                ["fuelType"] = new OpenApiString("DieselS10"),
                ["priceCentsPerLiter"] = new OpenApiInteger(648)
            };

            return;
        }

        if (context.Type == typeof(CreateRideRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["originLatitude"] = new OpenApiDouble(-23.55052),
                ["originLongitude"] = new OpenApiDouble(-46.633308),
                ["destinationLatitude"] = new OpenApiDouble(-23.56288),
                ["destinationLongitude"] = new OpenApiDouble(-46.65432),
                ["serviceTypeCode"] = new OpenApiString("LEVE"),
                ["regionCode"] = new OpenApiString("SP_CAPITAL"),
                ["surgeMultiplier"] = new OpenApiDouble(1.0),
                ["modifierCodes"] = new OpenApiArray
                {
                    new OpenApiString("NIGHT")
                }
            };

            return;
        }

        if (context.Type == typeof(UpdateLocationRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["latitude"] = new OpenApiDouble(-23.55052),
                ["longitude"] = new OpenApiDouble(-46.633308)
            };

            return;
        }

        if (context.Type == typeof(RegisterPaymentRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["method"] = new OpenApiString("pix"),
                ["amountCents"] = new OpenApiInteger(78000),
                ["notes"] = new OpenApiString("Valor combinado no local, pagamento offline."),
                ["evidenceUrls"] = new OpenApiArray
                {
                    new OpenApiString("https://cdn.guinchei.local/evidencias/recibo-123.jpg")
                }
            };
        }
    }
}
