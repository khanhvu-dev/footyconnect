using System.Text.Json;
using System.Text.Json.Serialization;

namespace FootyConnect.Application.Common.Results;

public sealed class ResultConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType
        && typeToConvert.GetGenericTypeDefinition() == typeof(Result<>);

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type valueType = typeToConvert.GetGenericArguments()[0];
        Type converterType = typeof(ResultJsonConverter<>).MakeGenericType(valueType);

        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }
}

public sealed class ResultJsonConverter<TValue> : JsonConverter<Result<TValue>>
{
    public override Result<TValue> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("Deserialization of Result is not supported.");

    public override void Write(Utf8JsonWriter writer, Result<TValue> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        writer.WritePropertyName("value");
        if (value.IsSuccess)
        {
            JsonSerializer.Serialize(writer, value.Value, options);
        }
        else
        {
            writer.WriteNullValue();
        }

        writer.WritePropertyName("isSuccess");
        writer.WriteBooleanValue(value.IsSuccess);

        writer.WritePropertyName("isFailure");
        writer.WriteBooleanValue(value.IsFailure);

        writer.WritePropertyName("error");
        JsonSerializer.Serialize(writer, value.Error, options);

        writer.WriteEndObject();
    }
}