using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class DepositVmValidationTests
{
    [Fact]
    public void Comment_max_30_chars()
    {
        //arrange...31 chars breaches the limit...
        var tooLong = new string('x', 31);

        //assert...should trip validation on Comment...
        var errs = VmValidationHelper.Validate(new DepositVm { AccountNumber = 1, Amount = 1m, Comment = tooLong });
        errs.ShouldHaveErrorFor(nameof(DepositVm.Comment));
    }
}
