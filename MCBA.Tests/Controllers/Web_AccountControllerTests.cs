using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Models;
using MCBA.Web.Controllers;
using MCBA.Web.Interface;
using MCBA.Web.ViewModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MCBA.Tests.TestHelpers;
using Moq;
using Xunit;

public class Web_AccountControllerTests
{
    [Fact]
    public async Task Withdraw_post_invalid_model_redisplays()
    {
        //arrange...mock accounts + seed session...
        var acc = new Mock<IAccountService>();
        acc.Setup(s => s.GetAccountsForCustomerAsync(It.IsAny<int>()))
           .Returns(Task.FromResult(new List<AccountDto>()));

        var tx = new Mock<ITransactionService>();
        var ctl = new AccountController(acc.Object, tx.Object);
        ctl.ControllerContext.HttpContext = new DefaultHttpContext { Session = new DummySession() };
        ctl.HttpContext.Session.SetInt32("CustomerID", 2100);

        //arrange...invalid amount...
        var vm = new WithdrawVm { AccountNumber = 4100, Amount = 0m };
        ctl.ModelState.AddModelError("Amount", "required");

        //act...
        var res = await ctl.Withdraw(vm) as ViewResult;

        //assert...
        res.Should().NotBeNull();
        res!.Model.Should().BeOfType<WithdrawVm>();
    }

    [Fact]
    public async Task Transfer_same_accounts_adds_model_error()
    {
        //arrange...same from/to...
        var acc = new Mock<IAccountService>();
        acc.Setup(s => s.GetAccountsForCustomerAsync(It.IsAny<int>()))
           .Returns(Task.FromResult(new List<AccountDto>()));

        var tx = new Mock<ITransactionService>();
        var ctl = new AccountController(acc.Object, tx.Object);
        ctl.ControllerContext.HttpContext = new DefaultHttpContext { Session = new DummySession() };
        ctl.HttpContext.Session.SetInt32("CustomerID", 2100);

        var vm = new TransferVm { FromAccountNumber = 4100, ToAccountNumber = 4100, Amount = 10 };

        //act...
        var res = await ctl.Transfer(vm) as ViewResult;

        //assert...invalid because same accounts...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }
}
