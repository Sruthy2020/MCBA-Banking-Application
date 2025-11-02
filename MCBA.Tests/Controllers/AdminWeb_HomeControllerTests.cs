using System.Linq;
using FluentAssertions;
using MCBA.Admin.Web.Controllers;
using MCBA.Admin.Web.Filters;
using MCBA.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

public class AdminWeb_HomeControllerTests
{
    [Fact]
    public void Index_returns_view_when_logged_in()
    {
        //arrange...seed a logged-in admin session...
        var ctl = new HomeController();
        MvcControllerTestHelpers.AttachHttpAndTempData(ctl, loggedIn: true);

        //act...hit index...
        var res = ctl.Index();

        //assert...should render the dashboard view...
        res.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public void HomeController_has_AdminAuthorize_attribute()
    {
        //arrange...reflect for attribute...
        var hasAttr = typeof(HomeController)
            .GetCustomAttributes(typeof(AdminAuthorizeAttribute), inherit: true)
            .Any();

        //assert...controller is protected...
        hasAttr.Should().BeTrue("HomeController should be protected by AdminAuthorize");
    }
}
