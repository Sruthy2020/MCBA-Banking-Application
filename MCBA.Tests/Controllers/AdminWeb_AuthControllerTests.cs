using System.Text; //for Encoding.UTF8...
using FluentAssertions;
using MCBA.Admin.Web.Controllers;
using MCBA.Tests.TestHelpers; //for MvcControllerTestHelpers + DummySession...
using Microsoft.AspNetCore.Http; //for DefaultHttpContext/ISession helpers...
using Microsoft.AspNetCore.Mvc;
using Xunit;

public class AdminWeb_AuthControllerTests
{
    [Fact]
    public void Login_get_returns_view()
    {
        var ctl = new AuthController();

        //wire up HttpContext + TempData (no login flag)...
        MvcControllerTestHelpers.AttachHttpAndTempData(ctl);

        var res = ctl.Login();

        res.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public void Login_post_valid_sets_session_and_redirects_home()
    {
        var ctl = new AuthController();

        //we need Session configured before calling the action...
        MvcControllerTestHelpers.AttachHttpAndTempData(ctl);

        var res = ctl.Login("admin", "admin") as RedirectToActionResult;

        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");

        //verify session flag was set (use Set/TryGetValue, not SetString)...
        ctl.HttpContext.Session.TryGetValue("AdminLoggedIn", out var bytes).Should().BeTrue();
        Encoding.UTF8.GetString(bytes!).Should().Be("true");
    }

    [Fact]
    public void Login_post_invalid_shows_error_and_returns_view()
    {
        var ctl = new AuthController();

        //need HttpContext + TempData for the action to run safely...
        MvcControllerTestHelpers.AttachHttpAndTempData(ctl);

        var res = ctl.Login("nope", "nope") as ViewResult;

        res.Should().NotBeNull();

        //ViewBag is dynamic; cast to string before asserting...
        ((string)ctl.ViewBag.Error).Should().Be("Invalid credentials.");
    }

    [Fact]
    public void Logout_clears_session_and_redirects_to_login()
    {
        var ctl = new AuthController();

        //attach session & tempdata...
        MvcControllerTestHelpers.AttachHttpAndTempData(ctl);

        //prime the session with the admin flag (SetString is an extension; use Set)...
        ctl.HttpContext.Session.Set("AdminLoggedIn", Encoding.UTF8.GetBytes("true"));

        var res = ctl.Logout() as RedirectToActionResult;

        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Login");

        //ensure the flag is gone after Logout...
        ctl.HttpContext.Session.TryGetValue("AdminLoggedIn", out _).Should().BeFalse();
    }
}
