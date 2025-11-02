using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Admin.Web.Controllers;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

public class AdminWeb_BillPaysControllerTests
{
    //helper to inject a named client bound to our fake handler...
    private static IHttpClientFactory FactoryFromHandler(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://fake/") };
        var mock = new Mock<IHttpClientFactory>();
        mock.Setup(f => f.CreateClient("AdminApi")).Returns(client);
        return mock.Object;
    }

    [Theory]
    [InlineData(null, "api/billpays")]
    [InlineData(true, "api/billpays?blocked=true")]
    [InlineData(false, "api/billpays")]
    public async Task Index_uses_expected_url(bool? blocked, string expectedPath)
    {
        //arrange...capture requested path and reply with small json payload...
        string? captured = null;
        var handler = new FakeHttpMessageHandler((req, ct) =>
        {
            captured = req.RequestUri!.PathAndQuery.TrimStart('/');
            var data = new[] { new BillPay { BillPayID = 1 } };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(data)
            });
        });

        //arrange...controller with the factory...
        var ctl = new BillPaysController(FactoryFromHandler(handler));

        //act...call index with different flags...
        var res = await ctl.Index(blocked) as ViewResult;

        //assert...api url matches what we expect...
        res.Should().NotBeNull();
        captured.Should().Be(expectedPath);
    }

    [Fact]
    public async Task Block_sets_flash_and_redirects()
    {
        //arrange...api returns 204 for block call...
        var handler = new FakeHttpMessageHandler((req, ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)));

        var ctl = new BillPaysController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...post block and follow redirect result...
        var res = await ctl.Block(12, blocked: true) as RedirectToActionResult;

        //assert...flash message and redirect back to Index...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(BillPaysController.Index));
        ctl.TempData["Flash"].Should().Be("Bill was blocked.");
    }

    [Fact]
    public async Task Unblock_failure_sets_flash_failed()
    {
        //arrange...api fails with 500...
        var handler = new FakeHttpMessageHandler((req, ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var ctl = new BillPaysController(FactoryFromHandler(handler));
        MvcControllerTestHelpers.AttachTempData(ctl);

        //act...post unblock...
        var res = await ctl.Unblock(1, blocked: null) as RedirectToActionResult;

        //assert...flash shows failure...
        res.Should().NotBeNull();
        ctl.TempData["Flash"].Should().Be("Failed to unblock bill.");
    }
}
