using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class TransferVmValidationTests
{
    [Fact]
    public void From_and_To_required_and_amount_min()
    {
        //arrange...missing accounts + zero amount -> invalid...
        var bad = new TransferVm { FromAccountNumber = null, ToAccountNumber = null, Amount = 0m };
        var errs = VmValidationHelper.Validate(bad);

        //assert...all three validations should trigger...
        errs.ShouldHaveErrorFor(nameof(TransferVm.FromAccountNumber));
        errs.ShouldHaveErrorFor(nameof(TransferVm.ToAccountNumber));
        errs.ShouldHaveErrorFor(nameof(TransferVm.Amount));

        //arrange...valid minimal payload...
        var ok = new TransferVm { FromAccountNumber = 1, ToAccountNumber = 2, Amount = 0.01m };

        //assert...passes validation...
        VmValidationHelper.ShouldBeValid(ok);
    }

    [Fact]
    public void Comment_max_30_chars()
    {
        //arrange...comment too long...
        var tooLong = new string('y', 31);

        //assert...flags comment length...
        VmValidationHelper.Validate(new TransferVm { FromAccountNumber = 1, ToAccountNumber = 2, Amount = 1m, Comment = tooLong })
            .ShouldHaveErrorFor(nameof(TransferVm.Comment));
    }
}
