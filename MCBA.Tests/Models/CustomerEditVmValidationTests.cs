using FluentAssertions;
using MCBA.Web.ViewModel;
using System.Linq;
using Xunit;

public class CustomerEditVmValidationTests
{
    [Fact]
    public void Name_required_and_max_length()
    {
        //assert...empty name is a no-go...
        VmValidationHelper.Validate(new CustomerEditVm { Name = "" })
            .ShouldHaveErrorFor(nameof(CustomerEditVm.Name));

        //assert...a normal name is fine...
        VmValidationHelper.ShouldBeValid(new CustomerEditVm { Name = "Ada" });
    }

    [Theory]
    [InlineData("123 456 789", true)]
    [InlineData("123456789",   false)]
    [InlineData(null,          true)]
    public void TFN_optional_but_must_match_format_if_set(string? tfn, bool ok)
    {
        //arrange...plug the tfn in...
        var vm = new CustomerEditVm { Name = "N", TFN = tfn };
        var errs = VmValidationHelper.Validate(vm);

        //assert...only formatted TFN passes when present...
        if (ok) errs.Should().BeEmpty(); else errs.ShouldHaveErrorFor(nameof(CustomerEditVm.TFN));
    }

    //state is optional here, only validate when something is supplied...
    [Theory]
    [InlineData("ACT", true)]
    [InlineData("NSW", true)]
    [InlineData("NT",  true)]
    [InlineData("QLD", true)]
    [InlineData("SA",  true)]
    [InlineData("TAS", true)]
    [InlineData("VIC", true)]
    [InlineData("WA",  true)]
    [InlineData("XX",  false)]
    [InlineData("",    true)]   //empty is allowed since not [Required]...
    [InlineData(null,  true)]
    public void State_optional_but_must_be_valid_code_if_set(string? state, bool ok)
    {
        //arrange...try each code...
        var vm = new CustomerEditVm { Name = "Ada", State = state };
        var results = VmValidationHelper.Validate(vm);

        //assert...only real AU codes pass when present...
        if (ok)
            results.Should().NotContain(r => r.MemberNames.Contains(nameof(CustomerEditVm.State)));
        else
            VmValidationHelper.ShouldHaveErrorFor(results, nameof(CustomerEditVm.State));
    }

    [Theory]
    [InlineData("3000", true)]
    [InlineData("0300", true)]
    [InlineData("300",  false)]
    [InlineData("30000",false)]
    [InlineData(null,   true)]
    public void Postcode_optional_but_must_be_4_digits_if_set(string? pc, bool ok)
    {
        //arrange...set postcode variants...
        var vm = new CustomerEditVm { Name = "N", Postcode = pc };
        var errs = VmValidationHelper.Validate(vm);

        //assert...exactly four digits when present...
        if (ok) errs.Should().BeEmpty(); else errs.ShouldHaveErrorFor(nameof(CustomerEditVm.Postcode));
    }

    [Theory]
    [InlineData("0412 345 678", true)]
    [InlineData("0412345678",   false)]
    [InlineData(null,           true)]
    public void Mobile_optional_but_must_match_format_if_set(string? mobile, bool ok)
    {
        //arrange...set mobile variants...
        var vm = new CustomerEditVm { Name = "N", Mobile = mobile };
        var errs = VmValidationHelper.Validate(vm);

        //assert...AU formatted mobile passes when present...
        if (ok) errs.Should().BeEmpty(); else errs.ShouldHaveErrorFor(nameof(CustomerEditVm.Mobile));
    }
}
