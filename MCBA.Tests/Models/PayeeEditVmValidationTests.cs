using System.Linq; //for Any/Contains on member names...
using FluentAssertions;
using MCBA.Admin.Web.Models;
using Xunit;

public class PayeeEditVmValidationTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("Telstra", true)]
    public void Name_required(string name, bool ok)
    {
        //arrange...toggle name...
        var vm = new PayeeEditVm { Name = name, State = "VIC", Postcode = "3000", Phone = "(03) 1234 5678" };
        var results = VmValidationHelper.Validate(vm);

        //assert...empty name is invalid...
        if (ok) results.Should().BeEmpty();
        else results.ShouldHaveErrorFor(nameof(PayeeEditVm.Name));
    }

    [Theory]
    [InlineData("VIC", true)]
    [InlineData("XX", false)]
    public void State_must_be_valid(string state, bool ok)
    {
        //arrange...try a state code...
        var vm = new PayeeEditVm { Name = "A", State = state, Postcode = "3000", Phone = "(03) 1234 5678" };
        var results = VmValidationHelper.Validate(vm);

        //assert...only AU codes allowed...
        if (ok) results.Should().BeEmpty();
        else results.ShouldHaveErrorFor(nameof(PayeeEditVm.State));
    }

    [Theory]
    [InlineData("3000", true)]
    [InlineData("30", false)]
    public void Postcode_format(string pc, bool ok)
    {
        //arrange...test format variations...
        var vm = new PayeeEditVm { Name = "A", State = "VIC", Postcode = pc, Phone = "(03) 1234 5678" };
        var results = VmValidationHelper.Validate(vm);

        //assert...needs 4 digits...
        if (ok) results.Should().BeEmpty();
        else results.ShouldHaveErrorFor(nameof(PayeeEditVm.Postcode));
    }
}
