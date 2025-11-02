using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Admin.Web.Controllers;
using MCBA.Admin.Web.Models;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

public class AdminWeb_PayeesControllerTests
{
    //helper...wrap fake handler as named client "AdminApi"...
    private static IHttpClientFactory FactoryFromHandler(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://fake/") };
        var mock = new Mock<IHttpClientFactory>();
        mock.Setup(f => f.CreateClient("AdminApi")).Returns(client);
        return mock.Object;
    }

    [Fact]
    public async Task Index_success_returns_view_with_list()
    {
        //arrange...api returns a single payee...
        var handler = new FakeHttpMessageHandler((req, ct) =>
        {
            var list = new[] { new Payee { PayeeID = 1, Name = "A" } };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(list)
            });
        });

        var ctl = new PayeesController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...load page without filter...
        var res = await ctl.Index(postcode: null) as ViewResult;

        //assert...model is list with 1 row...
        res.Should().NotBeNull();
        var model = Assert.IsType<List<Payee>>(res!.Model);
        model.Should().HaveCount(1);
    }

    [Fact]
    public async Task Index_api_failure_sets_flash_and_returns_empty_list()
    {
        //arrange...throw on http to simulate outage...
        var handler = new FakeHttpMessageHandler((_, __) => throw new HttpRequestException("boom"));
        var ctl = new PayeesController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...with a filter...
        var res = await ctl.Index("3000") as ViewResult;

        //assert...flash set and empty list returned...
        res.Should().NotBeNull();
        var model = Assert.IsType<List<Payee>>(res!.Model);
        model.Should().BeEmpty();
        ctl.TempData["Flash"].Should().NotBeNull();
    }

    [Fact]
    public async Task Edit_get_found_maps_to_vm()
    {
        //arrange...api returns a payee entity...
        var payee = new Payee { PayeeID = 9, Name = "Telstra", State = "VIC", Postcode = "3000", Phone = "(03) 1234 5678" };
        var handler = new FakeHttpMessageHandler((req, ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(payee) }));

        var ctl = new PayeesController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...edit form...
        var res = await ctl.Edit(9) as ViewResult;

        //assert...view model populated from api...
        res.Should().NotBeNull();
        var vm = Assert.IsType<PayeeEditVm>(res!.Model);
        vm.PayeeID.Should().Be(9);
        vm.Name.Should().Be("Telstra");
    }

    [Fact]
    public async Task Edit_get_missing_returns_404()
    {
        //arrange...api returns null content...
        var handler = new FakeHttpMessageHandler((req, ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create((Payee?)null) }));

        //act...controller should 404...
        var ctl = new PayeesController(FactoryFromHandler(handler));
        var res = await ctl.Edit(999);

        //assert...not found result...
        res.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Edit_post_invalid_model_returns_view()
    {
        //arrange...force modelstate error...
        var handler = new FakeHttpMessageHandler((_, __) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var ctl = new PayeesController(FactoryFromHandler(handler));
        ctl.ModelState.AddModelError("Name", "Required");

        //act...post invalid vm...
        var vm = new PayeeEditVm { PayeeID = 1 };
        var res = await ctl.Edit(vm) as ViewResult;

        //assert...redisplay with same vm...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
    }

    [Fact]
    public async Task Edit_post_success_redirects_to_index_with_flash()
    {
        //arrange...api accepts update (204)...
        var handler = new FakeHttpMessageHandler((_, __) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)));

        var ctl = new PayeesController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...valid vm...
        var vm = new PayeeEditVm { PayeeID = 1, Name = "A", State = "VIC", Postcode = "3000", Phone = "(03) 1234 5678" };
        var res = await ctl.Edit(vm) as RedirectToActionResult;

        //assert...success flash + redirect...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(PayeesController.Index));
        ctl.TempData["Flash"].Should().Be("Payee updated.");
    }

    [Fact]
    public async Task Edit_post_problem_details_maps_to_modelstate()
    {
        //arrange...api returns problem+json with field error...
        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["Name"] = new[] { "Too short" }
        });

        var handler = new FakeHttpMessageHandler((_, __) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = JsonContent.Create(problem, options: new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            }));

        var ctl = new PayeesController(FactoryFromHandler(handler));

        //act...post a vm that triggers error...
        var vm = new PayeeEditVm { PayeeID = 1, Name = "x", State = "VIC", Postcode = "3000", Phone = "(03) 1234 5678" };
        var res = await ctl.Edit(vm) as ViewResult;

        //assert...modelstate contains Name error...
        res.Should().NotBeNull();
        ctl.ModelState.ContainsKey("Name").Should().BeTrue();
    }

    [Fact]
    public async Task Edit_post_api_unreachable_adds_model_error()
    {
        //arrange...throw to emulate network error...
        var handler = new FakeHttpMessageHandler((_, __) => throw new HttpRequestException("down"));
        var ctl = new PayeesController(FactoryFromHandler(handler));

        //act...post valid vm but api fails...
        var vm = new PayeeEditVm { PayeeID = 1, Name = "A", State = "VIC", Postcode = "3000", Phone = "(03) 1234 5678" };
        var res = await ctl.Edit(vm) as ViewResult;

        //assert...a model error is added...
        res.Should().NotBeNull();
        ctl.ModelState.ErrorCount.Should().BeGreaterThan(0);
    }
}
