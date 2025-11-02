using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class CustomerProfileAccountRowTests
{
    [Theory]
    [InlineData("S", "Savings")]
    [InlineData("C", "Checking")]
    [InlineData("?", "?")]
    public void AccountTypeName_maps_profile_labels(string code, string expected)
    {
        //arrange...profile row with account code...
        var row = new CustomerProfileVm.AccountRow { AccountType = code };

        //assert...friendly label matches...
        row.AccountTypeName.Should().Be(expected);
    }
}
