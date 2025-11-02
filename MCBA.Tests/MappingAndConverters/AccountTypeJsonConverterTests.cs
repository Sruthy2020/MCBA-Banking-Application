using System.Text.Json;
using MCBA.Infrastructure.Models;
using Xunit;

public class AccountTypeJsonConverterTests
{
    [Theory]
    [InlineData("\"S\"", AccountType.Savings)]
    [InlineData("\"C\"", AccountType.Checking)]
    public void Read_parses_single_letters(string json, AccountType expected)
    {
        //arrange...wire the custom converter...
        var opt = new JsonSerializerOptions();
        opt.Converters.Add(new AccountTypeJsonConverter());

        //act...deserialize the tiny json payload...
        var val = JsonSerializer.Deserialize<AccountType>(json, opt);

        //assert...maps code to enum...
        Assert.Equal(expected, val);
    }
}
