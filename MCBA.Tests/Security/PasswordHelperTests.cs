using FluentAssertions;
using MCBA.Web.Security;
using Xunit;

public class PasswordHelperTests
{
    //legacy plaintext should verify and request an upgrade hash...
    [Fact]
    public void VerifyOrUpgrade_plaintext_match_triggers_upgrade()
    {
        //arrange...simulate old storage with plaintext...
        var plaintext = "abc12345";
        var stored = plaintext; //legacy...

        //act...verify against helper...
        var (ok, upgraded) = PasswordHelper.VerifyOrUpgrade(plaintext, stored);

        //assert...match is true and we get a replacement hash suggestion...
        ok.Should().BeTrue();
        upgraded.Should().NotBeNull();
    }
}
