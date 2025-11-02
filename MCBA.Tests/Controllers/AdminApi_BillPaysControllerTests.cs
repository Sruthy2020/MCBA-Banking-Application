using System.Threading.Tasks;
using System.Collections.Generic;
using FluentAssertions;
using MCBA.AdminApi.Controllers;
using MCBA.AdminApi.Repositories;
using MCBA.Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

//these tests focus on controller wiring/behavior, not business logic...
//we mock the repository and verify correct status codes + calls flow through...

public class AdminApi_BillPaysControllerTests
{
    [Fact]
    public async Task GetById_found_returns_ok()
    {
        //arrange...create a strict-ish mock that returns a concrete entity for id=1...
        var repo = new Mock<IBillPayRepository>();
        repo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new BillPay { BillPayID = 1 });

        //arrange...controller under test uses the mocked repo...
        var ctl = new BillPaysController(repo.Object);

        //act...invoke the endpoint with the id that we wired above...
        var res = await ctl.GetById(1);

        //assert...result should be OkObjectResult and not 404/500 etc...
        res.Result.Should().BeOfType<OkObjectResult>();

        //assert...optional sanity: the payload should be the exact instance we returned...
        (res.Result as OkObjectResult)!.Value.Should().BeOfType<BillPay>()
            .Which.BillPayID.Should().Be(1);
    }

    [Fact]
    public async Task GetById_not_found_returns_404()
    {
        //arrange...mock returns null to simulate a missing billpay...
        var repo = new Mock<IBillPayRepository>();
        repo.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((BillPay?)null);

        //arrange...controller with mocked repo...
        var ctl = new BillPaysController(repo.Object);

        //act...ask for an id that we set up to be missing...
        var res = await ctl.GetById(999);

        //assert...should be a NotFoundResult when repo yields null...
        res.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Block_and_Unblock_return_NoContent()
    {
        //arrange...we don’t need return values for block/unblock, just verify calls...
        var repo = new Mock<IBillPayRepository>();
        var ctl = new BillPaysController(repo.Object);

        //act...invoke both endpoints on the same id...
        var block = await ctl.Block(1);
        var unblock = await ctl.Unblock(1);

        //assert...controller should return 204-no content for both actions...
        block.Should().BeOfType<NoContentResult>();
        unblock.Should().BeOfType<NoContentResult>();

        //assert...ensure the correct repo methods were called exactly once...
        repo.Verify(r => r.BlockAsync(1), Times.Once);   //repo receives block call once...
        repo.Verify(r => r.UnblockAsync(1), Times.Once); //repo receives unblock call once...
        repo.VerifyNoOtherCalls(); //no stray calls were made...
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Get_returns_ok_and_passes_blocked_to_repo(bool? blocked)
    {
        //arrange...prepare a known list so we can assert identity preservation...
        var expected = new List<BillPay> { new() { BillPayID = 1 } };

        //arrange...strict mock to ensure exactly one expected call with exact arg...
        var repo = new Mock<IBillPayRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetAllAsync(blocked)).ReturnsAsync(expected);

        //arrange...controller with mocked repo...
        var ctl = new BillPaysController(repo.Object);

        //act...call GET /api/billpays?blocked={value} equivalent...
        var res = await ctl.Get(blocked);

        //act...unbox to 200 result to inspect payload...
        var ok = res.Result as OkObjectResult;

        //assert...should not be null and should hold the same list instance...
        ok.Should().NotBeNull(); //controller must return ok when repo succeeds...
        ok!.Value.Should().BeSameAs(expected); //no extra mapping or copying here...

        //assert...verify the repo call happened exactly once with the same arg...
        repo.Verify(r => r.GetAllAsync(blocked), Times.Once);
        repo.VerifyNoOtherCalls(); //no hidden extra work performed...
    }
}
