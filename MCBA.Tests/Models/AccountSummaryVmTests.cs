using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class AccountSummaryVmTests
{
    [Theory]
    [InlineData("S", "Savings")]
    [InlineData("C", "Checking")]
    [InlineData("X", "X")]
    [InlineData("",  "")]
    public void AccountTypeName_maps_expected_labels(string code, string expected)
    {
        //arrange...make a vm with the raw code...
        var vm = new AccountSummaryVm { AccountType = code };

        //assert...friendly name matches what we expect...
        vm.AccountTypeName.Should().Be(expected);
    }
}
