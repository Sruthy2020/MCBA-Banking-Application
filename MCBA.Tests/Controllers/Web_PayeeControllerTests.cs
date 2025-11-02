using System;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Controllers;
using MCBA.Web.ViewModel;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class Web_PayeeControllerTests
{
    //fake url helper so Url.IsLocalUrl works in tests...
    private sealed class FakeUrlHelper : IUrlHelper
    {
        public FakeUrlHelper(ActionContext ctx) => ActionContext = ctx;
        public ActionContext ActionContext { get; }
        public bool IsLocalUrl(string? url) =>
            !string.IsNullOrEmpty(url) && url.StartsWith("/") && !url.StartsWith("//") && !url.StartsWith("/\\");
        string? IUrlHelper.Action(UrlActionContext actionContext) => string.Empty;
        string? IUrlHelper.Content(string? contentPath) => contentPath;
        bool IUrlHelper.IsLocalUrl(string? url) => IsLocalUrl(url);
        string? IUrlHelper.Link(string? routeName, object? values) => string.Empty;
        string? IUrlHelper.RouteUrl(UrlRouteContext routeContext) => string.Empty;
        public string? Action(string? action, string? controller, object? values, string? protocol, string? host, string? fragment) => string.Empty;
    }

    //helper...compose payee controller with url+session+tempdata...
    private static PayeeController Build(out MCBA.Infrastructure.MCBADbContext db)
    {
        db = DbContextFactory.Create(nameof(Web_PayeeControllerTests) + Guid.NewGuid().ToString("N"));
        var ctl = new PayeeController(db);

        var http = new DefaultHttpContext { Session = new DummySession() };

        ctl.ControllerContext = new ControllerContext
        {
            HttpContext = http,
            RouteData = new RouteData(),
            ActionDescriptor = new ControllerActionDescriptor()
        };

        ctl.Url = new UrlHelper(ctl.ControllerContext);
        ctl.TempData = TempDataHelpers.CreateTempData(http);
        return ctl;
    }

    [Fact]
    public void Create_get_roundtrips_returnUrl()
    {
        //arrange...
        var ctl = Build(out _);

        //act...
        var res = ctl.Create("/BillPay/Create?from=payee") as ViewResult;

        //assert...return url is preserved in vm...
        res.Should().NotBeNull();
        var vm = res!.Model.As<PayeeCreateVm>();
        vm.ReturnUrl.Should().Be("/BillPay/Create?from=payee");
    }

    [Fact]
    public async Task Create_post_invalid_model_redisplays_and_doesnt_save()
    {
        //arrange...invalid name...
        var ctl = Build(out var db);
        var vm = new PayeeCreateVm { Name = "", ReturnUrl = "/BillPay/Create" };
        ctl.ModelState.AddModelError("Name", "required");

        //act...
        var res = await ctl.Create(vm) as ViewResult;

        //assert...no save and same vm back...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
        (await db.Payees.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Create_post_valid_saves_and_redirects_to_local_returnUrl()
    {
        //arrange...happy path with local return url...
        var ctl = Build(out var db);
        var vm = new PayeeCreateVm
        {
            Name = "  Water Co  ",
            Address = "  1 Street  ",
            City = "  Melbourne ",
            State = " vic ",
            Postcode = " 3000 ",
            Phone = " (03) 1234 5678 ",
            ReturnUrl = "/BillPay/Create"
        };

        //act...
        var res = await ctl.Create(vm) as RedirectResult;

        //assert...redirect to return url and normalized fields saved...
        res.Should().NotBeNull();
        res!.Url.Should().Be("/BillPay/Create");

        var row = await db.Payees.SingleAsync();
        row.Name.Should().Be("Water Co");
        row.Address.Should().Be("1 Street");
        row.City.Should().Be("Melbourne");
        row.State.Should().Be("VIC");
        row.Postcode.Should().Be("3000");
        row.Phone.Should().Be("(03) 1234 5678");
        ctl.TempData["Flash"]!.ToString().Should().Contain("Payee added.");
    }

    [Fact]
    public async Task Create_post_valid_with_non_local_returnUrl_redirects_to_billpay_create()
    {
        //arrange...non-local return url must be ignored...
        var ctl = Build(out var db);
        var vm = new PayeeCreateVm
        {
            Name = "Telco",
            Address = "A",
            City = "B",
            State = "NSW",
            Postcode = "2000",
            Phone = "123",
            ReturnUrl = "https://evil.example/phish"
        };

        //act...
        var res = await ctl.Create(vm) as RedirectToActionResult;

        //assert...safe redirect to billpay/create...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(BillPayController.Create));
        res.ControllerName.Should().Be("BillPay");
        (await db.Payees.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_post_valid_without_returnUrl_redirects_to_billpay_create()
    {
        //arrange...no return url provided...
        var ctl = Build(out var db);
        var vm = new PayeeCreateVm
        {
            Name = "Power",
            Address = "A",
            City = "B",
            State = "QLD",
            Postcode = "4000",
            Phone = "321"
        };

        //act...
        var res = await ctl.Create(vm) as RedirectToActionResult;

        //assert...default redirect to billpay/create...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(BillPayController.Create));
        res.ControllerName.Should().Be("BillPay");
        (await db.Payees.CountAsync()).Should().Be(1);
    }
}
