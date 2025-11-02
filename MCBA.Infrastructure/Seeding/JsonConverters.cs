using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using MCBA.Infrastructure.Models;

namespace MCBA.Infrastructure.Seeding;

//json converter to accept flexible account type inputs (S/C/savings/checking/etc)...
public sealed class AccountTypeConverter : JsonConverter<AccountType>
{
    //read: normalize a bunch of possible inputs into our enum...
    public override AccountType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        //strings like "S", "savings", "C", "checking"/"cheque"/"cheq"...
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString()?.Trim() ?? "";
            s = s.Trim('"'); //just in case the input has extra quotes...
            if (string.Equals(s, "S", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("sav", StringComparison.OrdinalIgnoreCase))
                return AccountType.Savings;

            if (string.Equals(s, "C", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("check", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("cheq", StringComparison.OrdinalIgnoreCase))
                return AccountType.Checking;
        }

        //numbers map directly (0/1) if someone encoded it that way...
        if (reader.TokenType == JsonTokenType.Number)
        {
            var i = reader.GetInt32();
            return (AccountType)i;
        }

        //anything else is invalid...
        throw new JsonException("Invalid AccountType value.");
    }

    //write: keep it compact as "S" or "C" when we serialize...
    public override void Write(Utf8JsonWriter writer, AccountType value, JsonSerializerOptions options)
        => writer.WriteStringValue(value == AccountType.Savings ? "S" : "C");
}

//json converter for aussie-style datetimes, but also handles iso8601 and unix ms...
public sealed class AusDateTimeConverter : JsonConverter<DateTime>
{
    //supported date/time formats (local-friendly and iso variants)...
    private static readonly string[] Formats =
    {
        "d/M/yyyy h:mm:ss tt", "dd/MM/yyyy hh:mm:ss tt",
        "d/M/yyyy h:mm tt",    "dd/MM/yyyy hh:mm tt",
        "yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ss.fffZ",
        "o"
    };

    //read: parse using en-AU rules first, then fallback to general parse or unix ms...
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        //string inputs: try the known formats with AU culture, treat as utc...
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString() ?? "";
            if (DateTime.TryParseExact(
                    s, Formats,
                    CultureInfo.GetCultureInfo("en-AU"),
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var dt))
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);

            //last resort: general parse (still normalize to utc kind)...
            if (DateTime.TryParse(s, out dt))
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        }

        //numeric inputs: treat as unix epoch milliseconds...
        if (reader.TokenType == JsonTokenType.Number)
        {
            var ms = reader.GetInt64();
            return DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime;
        }

        //if it’s neither string nor number, we don’t know how to handle it...
        throw new JsonException("Invalid DateTime format.");
    }

    //write: always output iso8601 in utc (round-trippable)...
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToUniversalTime().ToString("o"));
}
