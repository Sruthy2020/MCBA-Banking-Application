using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class ChangePasswordVmValidationTests
{
    [Fact]
    public void NewPassword_requires_letter_and_number_and_min_length()
    {
        //arrange...no number -> invalid...
        var vm1 = new ChangePasswordVm { CurrentPassword = "a", NewPassword = "short7", ConfirmNewPassword = "short7" };
        VmValidationHelper.Validate(vm1).ShouldHaveErrorFor(nameof(ChangePasswordVm.NewPassword));

        //arrange...no digit -> invalid...
        var vm2 = new ChangePasswordVm { CurrentPassword = "a", NewPassword = "abcdefgh", ConfirmNewPassword = "abcdefgh" };
        VmValidationHelper.Validate(vm2).ShouldHaveErrorFor(nameof(ChangePasswordVm.NewPassword));

        //arrange...meets length + has letters+digits -> valid...
        var ok = new ChangePasswordVm { CurrentPassword = "a", NewPassword = "abcde123", ConfirmNewPassword = "abcde123" };
        VmValidationHelper.ShouldBeValid(ok);
    }

    [Fact]
    public void ConfirmNewPassword_must_match()
    {
        //arrange...mismatch confirm -> invalid...
        var vm = new ChangePasswordVm { CurrentPassword = "a", NewPassword = "abcde123", ConfirmNewPassword = "DIFF1234" };

        //assert...flag the mismatch...
        VmValidationHelper.Validate(vm).ShouldHaveErrorFor(nameof(ChangePasswordVm.ConfirmNewPassword));
    }
}
