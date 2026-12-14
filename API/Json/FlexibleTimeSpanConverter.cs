using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace API.Json
{
    // Frontend <input type="time"> alanı saati "HH:mm" (ör. "16:00") olarak gönderir; ancak
    // System.Text.Json'un varsayılan TimeSpan deserializer'ı yalnızca "HH:mm:ss" ("c") biçimini
    // kabul eder → "16:00" çevrilemiyor, tüm DTO bağlanamıyordu ("The dto field is required.").
    // Bu dönüştürücü "HH:mm", "HH:mm:ss" ve standart TimeSpan biçimlerini esnek şekilde kabul eder.
    // Serileştirme (yazma) varsayılanla aynı kalır ("HH:mm:ss") → okuma yolu bozulmaz.
    public sealed class FlexibleTimeSpanConverter : JsonConverter<TimeSpan>
    {
        public static TimeSpan Parse(string? raw)
        {
            var s = (raw ?? string.Empty).Trim();
            if (s.Length == 0) return TimeSpan.Zero;
            // "HH:mm" → "HH:mm:00"
            if (s.Length == 5 && s[2] == ':') s += ":00";
            if (TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out var ts)) return ts;
            throw new JsonException($"Geçersiz saat değeri: '{raw}'. Beklenen biçim HH:mm veya HH:mm:ss.");
        }

        public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return TimeSpan.Zero;
            return Parse(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString("c", CultureInfo.InvariantCulture));
    }

    // Nullable TimeSpan? alanları (ör. ConstraintSetting öğle arası başlangıç/bitiş) için.
    public sealed class FlexibleNullableTimeSpanConverter : JsonConverter<TimeSpan?>
    {
        public override TimeSpan? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            var s = reader.GetString();
            if (string.IsNullOrWhiteSpace(s)) return null;
            return FlexibleTimeSpanConverter.Parse(s);
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan? value, JsonSerializerOptions options)
        {
            if (value is null) writer.WriteNullValue();
            else writer.WriteStringValue(value.Value.ToString("c", CultureInfo.InvariantCulture));
        }
    }
}
