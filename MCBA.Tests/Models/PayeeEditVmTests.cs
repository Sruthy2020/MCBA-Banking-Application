using System.Linq; //for Any/Contains on member names...
using FluentAssertions;
using MCBA.Admin.Web.Models;
using Xunit;

public class PayeeEditVmTests
{
    [Fact]
    public void Valid_model_passes_validation()
    {
        //arrange...everything filled correctly...
        var vm = new PayeeEditVm
        {
            PayeeID = 1,
            Name = "A",
            State = "VIC",
            Postcode = "3000",
            Phone = "(03) 1234 5678"
        };

        //assert...no validation errors...
        var results = VmValidationHelper.Validate(vm);
        results.Should().BeEmpty();
    }

    [Fact]
    public void Invalid_phone_fails()
    {
        //arrange...bad phone format...
        var vm = new PayeeEditVm
        {
            PayeeID = 1,
            Name = "A",
            State = "VIC",
            Postcode = "3000",
            Phone = "123"
        };

        //assert...phone rule should fire...
        var results = VmValidationHelper.Validate(vm);
        results.ShouldHaveErrorFor(nameof(PayeeEditVm.Phone));
    }
}
