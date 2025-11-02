using System;
using System.Text.Json;
using MCBA.Infrastructure.Seeding;
using Xunit;

public class AusDateTimeConverterTests
{
    [Theory]
    [InlineData("\"1/2/2024 5:10 pm\"")]
    [InlineData("\"2024-02-01T07:10:00Z\"")]
    public void Read_supports_au_and_iso(string json)
    {
        //arrange...add our AU-friendly converter...
        var opt = new JsonSerializerOptions();
        opt.Converters.Add(new AusDateTimeConverter());

        //act...parse both AU and ISO formats...
        var dt = JsonSerializer.Deserialize<DateTime>(json, opt);

        //assert...converter normalizes to utc...
        Assert.Equal(DateTimeKind.Utc, dt.Kind);
    }
}

