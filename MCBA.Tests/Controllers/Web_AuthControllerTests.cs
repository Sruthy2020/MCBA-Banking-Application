using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Controllers;
using MCBA.Web.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

public class Web_AuthControllerTests_Other
{
    //helper...compose auth controller with in-memory db + session...
    private static AuthController Build(out MCBA.Infrastructure.MCBADbContext db, int? customerId = null)
    {
        db = DbContextFactory.Create(nameof(Web_AuthControllerTests_Other) + System.Guid.NewGuid().ToString("N"));
        var ctl = new AuthController(new MCBA.Web.Services.LoginService(db), db);

        var http = new DefaultHttpContext { Session = new DummySession() };
        if (customerId.HasValue) http.Session.SetInt32("CustomerID", customerId.Value);

        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        ctl.TempData = TempDataHelpers.CreateTempData(http); //needed for flashes...
        return ctl;
    }

    [Fact]
    public void Login_get_returns_view_with_vm()
    {
        //arrange...
        var ctl = Build(out _);

        //act...
        var res = ctl.Login() as ViewResult;

        //assert...has login vm...
        res.Should().NotBeNull();
        res!.Model.Should().BeOfType<MCBA.Web.ViewModel.LoginVm>();
    }

    [Fact]
    public async Task Login_post_invalid_model_returns_same_view()
    {
        //arrange...force modelstate error...
        var ctl = Build(out _);
        var vm = new MCBA.Web.ViewModel.LoginVm { LoginID = "", Password = "" };
        ctl.ModelState.AddModelError("LoginID", "required");

        //act...
        var res = await ctl.Login(vm) as ViewResult;

        //assert...same vm back...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
    }

    [Fact]
    public async Task Login_post_bad_creds_adds_model_error()
    {
        //arrange...db empty so creds fail...
        var ctl = Build(out _);
        var vm = new MCBA.Web.ViewModel.LoginVm { LoginID = "00000001", Password = "nope" };

        //act...
        var res = await ctl.Login(vm) as ViewResult;

        //assert...modelstate contains error...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Login_post_good_creds_sets_session_and_redirects()
    {
        //arrange...seed login row...
        var ctl = Build(out var db);
        db.Customers.Add(new Customer { CustomerID = 2100, Name = "Ada" });
        db.Logins.Add(new Login { CustomerID = 2100, LoginID = "00002100", PasswordHash = PasswordHelper.Hash("p@ss") });
        await db.SaveChangesAsync();

        //act...valid login...
        var vm = new MCBA.Web.ViewModel.LoginVm { LoginID = "00002100", Password = "p@ss" };
        var res = await ctl.Login(vm) as RedirectToActionResult;

        //assert...redirect + session populated...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        ctl.HttpContext.Session.GetInt32("CustomerID").Should().Be(2100);
        ctl.HttpContext.Session.GetString("Name").Should().Be("Ada");
    }

    [Fact]
    public void Logout_clears_session_and_redirects()
    {
        //arrange...pretend logged-in...
        var ctl = Build(out _, customerId: 2100);

        //act...
        var res = ctl.Logout() as RedirectToActionResult;

        //assert...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Login");
        ctl.HttpContext.Session.GetInt32("CustomerID").Should().BeNull();
    }

    [Fact]
    public void ChangePassword_get_requires_login()
    {
        //arrange...no session...
        var ctl = Build(out _);

        //act...
        var res = ctl.ChangePassword() as RedirectToActionResult;

        //assert...bounce to login...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Login");
    }

    [Fact]
    public void ChangePassword_get_logged_in_returns_view()
    {
        //arrange...with session...
        var ctl = Build(out _, customerId: 1);

        //act...
        var res = ctl.ChangePassword() as ViewResult;

        //assert...renders vm...
        res.Should().NotBeNull();
        res!.Model.Should().BeOfType<MCBA.Web.ViewModel.ChangePasswordVm>();
    }

    [Fact]
    public async Task ChangePassword_invalid_model_returns_view()
    {
        //arrange...force invalid...
        var ctl = Build(out _, customerId: 1);
        var vm = new MCBA.Web.ViewModel.ChangePasswordVm { CurrentPassword = "", NewPassword = "", ConfirmNewPassword = "" };
        ctl.ModelState.AddModelError("CurrentPassword", "required");

        //act...
        var res = await ctl.ChangePassword(vm) as ViewResult;

        //assert...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
    }

    [Fact]
    public async Task ChangePassword_no_login_row_adds_error()
    {
        //arrange...customer exists but no login row...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        await db.SaveChangesAsync();

        //act...
        var vm = new MCBA.Web.ViewModel.ChangePasswordVm { CurrentPassword = "x", NewPassword = "new12345", ConfirmNewPassword = "new12345" };
        var res = await ctl.ChangePassword(vm) as ViewResult;

        //assert...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ChangePassword_same_as_current_rejected()
    {
        //arrange...seed login with "same"...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Logins.Add(new Login { CustomerID = 1, LoginID = "00000001", PasswordHash = PasswordHelper.Hash("same") });
        await db.SaveChangesAsync();

        //act...try reuse same password...
        var vm = new MCBA.Web.ViewModel.ChangePasswordVm { CurrentPassword = "same", NewPassword = "same", ConfirmNewPassword = "same" };
        var res = await ctl.ChangePassword(vm) as ViewResult;

        //assert...rejected...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ChangePassword_success_updates_hash_and_redirects()
    {
        //arrange...seed old password and logged-in user...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Logins.Add(new Login { CustomerID = 1, LoginID = "00000001", PasswordHash = PasswordHelper.Hash("old") });
        await db.SaveChangesAsync();

        //act...change to new password...
        var vm = new MCBA.Web.ViewModel.ChangePasswordVm { CurrentPassword = "old", NewPassword = "new12345", ConfirmNewPassword = "new12345" };
        var res = await ctl.ChangePassword(vm) as RedirectToActionResult;

        //assert...redirect and hash updated...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Customer");

        var row = await db.Logins.SingleAsync(l => l.LoginID == "00000001");
        var (ok, _) = PasswordHelper.VerifyOrUpgrade("new12345", row!.PasswordHash);
        ok.Should().BeTrue();

        var (oldOk, _) = PasswordHelper.VerifyOrUpgrade("old", row.PasswordHash);
        oldOk.Should().BeFalse();
    }
}
