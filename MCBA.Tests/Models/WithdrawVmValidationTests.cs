using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class WithdrawVmValidationTests
{
    [Fact]
    public void Account_range_and_amount_min()
    {
        //arrange...too-small account + zero amount...
        var bad = new WithdrawVm { AccountNumber = 99, Amount = 0m };
        var errs = VmValidationHelper.Validate(bad);

        //assert...both validations should fail...
        errs.ShouldHaveErrorFor(nameof(WithdrawVm.AccountNumber));
        errs.ShouldHaveErrorFor(nameof(WithdrawVm.Amount));

        //arrange...good minimal payload...
        var ok = new WithdrawVm { AccountNumber = 1000, Amount = 0.01m };

        //assert...passes validation...
        VmValidationHelper.ShouldBeValid(ok);
    }

    [Fact]
    public void Comment_max_30_chars()
    {
        //arrange...comment length overflow...
        var tooLong = new string('c', 31);

        //assert...flags comment length rule...
        VmValidationHelper.Validate(new WithdrawVm { AccountNumber = 1000, Amount = 1m, Comment = tooLong })
            .ShouldHaveErrorFor(nameof(WithdrawVm.Comment));
    }
}
