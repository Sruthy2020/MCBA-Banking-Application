using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MCBA.Infrastructure.Models
{
    //json converter for accounttype <-> "S"/"C"...
    public sealed class AccountTypeJsonConverter : JsonConverter<AccountType>
    {
        //read: accept "S" or "C" (case insensitive), otherwise blow up to catch bad data early...
        public override AccountType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var s = reader.GetString();
            return (s ?? "").Trim().ToUpperInvariant() switch
            {
                "S" => AccountType.Savings,
                "C" => AccountType.Checking,
                _   => throw new JsonException($"Unknown account type '{s}'.")
            };
        }

        //write: emit compact single letter code...
        public override void Write(Utf8JsonWriter writer, AccountType value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value == AccountType.Savings ? "S" : "C");
        }
    }
}

