using System.Text.Json;
using System.Text.Json.Serialization;
using Guinchei.Domain.Payments;

namespace Guinchei.Api.Serialization;

public sealed class PaymentMethodJsonConverter : JsonConverter<PaymentMethod>
{
    public override PaymentMethod Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Payment method must be a string.");
        }

        var value = reader.GetString();
        return value?.Trim().ToLowerInvariant() switch
        {
            "cash" => PaymentMethod.Cash,
            "pix" => PaymentMethod.Pix,
            "card_external" => PaymentMethod.CardExternal,
            "other" => PaymentMethod.Other,
            _ => throw new JsonException($"Invalid payment method '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, PaymentMethod value, JsonSerializerOptions options)
    {
        var serialized = value switch
        {
            PaymentMethod.Cash => "cash",
            PaymentMethod.Pix => "pix",
            PaymentMethod.CardExternal => "card_external",
            PaymentMethod.Other => "other",
            _ => throw new JsonException($"Invalid payment method '{value}'.")
        };

        writer.WriteStringValue(serialized);
    }
}

public sealed class PaymentStatusJsonConverter : JsonConverter<PaymentStatus>
{
    public override PaymentStatus Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Payment status must be a string.");
        }

        var value = reader.GetString();
        return value?.Trim().ToLowerInvariant() switch
        {
            "declared" => PaymentStatus.Declared,
            "confirmed" => PaymentStatus.Confirmed,
            "disputed" => PaymentStatus.Disputed,
            _ => throw new JsonException($"Invalid payment status '{value}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, PaymentStatus value, JsonSerializerOptions options)
    {
        var serialized = value switch
        {
            PaymentStatus.Declared => "declared",
            PaymentStatus.Confirmed => "confirmed",
            PaymentStatus.Disputed => "disputed",
            _ => throw new JsonException($"Invalid payment status '{value}'.")
        };

        writer.WriteStringValue(serialized);
    }
}
