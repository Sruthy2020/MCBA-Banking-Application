using System; // for InvalidOperationException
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

public class Web_AccountController_MoreScenariosTests
{
    //helper...build controller with session+tempdata and mocked services...
    private static AccountController BuildCtl(
        out Mock<IAccountService> accMock,
        out Mock<ITransactionService> txMock,
        List<AccountDto>? accounts = null)
    {
        accMock = new Mock<IAccountService>();
        txMock  = new Mock<ITransactionService>();

        //arrange...default two accounts for customer 2100...
        accounts ??= new List<AccountDto>
        {
            new() { AccountNumber = 4100, AccountType = AccountType.Savings,  Balance = 100, CustomerID=2100 },
            new() { AccountNumber = 4101, AccountType = AccountType.Checking, Balance = 250, CustomerID=2100 },
        };

        //arrange...mock service returns our accounts...
        accMock.Setup(s => s.GetAccountsForCustomerAsync(It.IsAny<int>()))
               .ReturnsAsync(accounts);

        //arrange...wire controller + session...
        var ctl = new AccountController(accMock.Object, txMock.Object);
        var http = new DefaultHttpContext { Session = new DummySession() };
        http.Session.SetInt32("CustomerID", 2100);
        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        ctl.TempData = TempDataHelpers.CreateTempData(http);
        return ctl;
    }

    // -------- Deposit --------

    [Fact]
    public async Task Deposit_get_populates_accounts_and_preselects_first()
    {
        //arrange...controller with two accounts...
        var ctl = BuildCtl(out var _, out var _);

        //act...show deposit form...
        var res = await ctl.Deposit() as ViewResult;

        //assert...first account preselected and list loaded...
        res.Should().NotBeNull();
        var vm = res!.Model.As<DepositVm>();
        vm.Accounts.Should().HaveCount(2);
        vm.AccountNumber.Should().Be(4100);
    }

    [Fact]
    public async Task Deposit_post_account_not_owned_adds_model_error()
    {
        //arrange...user owns 4100/4101, we post 4999...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new DepositVm { AccountNumber = 4999, Amount = 10m };

        //act...submit invalid account...
        var res = await ctl.Deposit(vm) as ViewResult;

        //assert...modelstate invalid and view redisplayed...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmDeposit_success_redirects_and_calls_service()
    {
        //arrange...transaction service returns success...
        var ctl = BuildCtl(out var acc, out var tx);
        tx.Setup(s => s.DepositAsync(It.IsAny<DepositRequest>()))
          .ReturnsAsync(new TransactionResult { AccountNumber = 4100, NewBalance = 110 });

        //act...post a valid deposit...
        var vm = new DepositVm { AccountNumber = 4100, Amount = 10m, Comment = "yay" };
        var res = await ctl.ConfirmDeposit(vm) as RedirectToActionResult;

        //assert...redirect home and request payload matches...
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        tx.Verify(s => s.DepositAsync(It.Is<DepositRequest>(r =>
            r.CustomerID == 2100 &&
            r.AccountNumber == 4100 &&
            r.Amount == 10m &&
            r.Comment == "yay"
        )), Times.Once);
    }

    [Fact]
    public async Task ConfirmDeposit_non_positive_amount_redirects_with_flash()
    {
        //arrange...amount 0 should be rejected...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new DepositVm { AccountNumber = 4100, Amount = 0m };

        //act...submit...
        var res = await ctl.ConfirmDeposit(vm) as RedirectToActionResult;

        //assert...redirect back to deposit page...
        res!.ActionName.Should().Be("Deposit");
    }

    // -------- Withdraw --------

    [Fact]
    public async Task Withdraw_get_populates_accounts_and_preselects_first()
    {
        //arrange...controller with accounts...
        var ctl = BuildCtl(out var _, out var _);

        //act...show withdraw form...
        var res = await ctl.Withdraw() as ViewResult;

        //assert...list+preselection ok...
        res.Should().NotBeNull();
        var vm = res!.Model.As<WithdrawVm>();
        vm.Accounts.Should().HaveCount(2);
        vm.AccountNumber.Should().Be(4100);
    }

    [Fact]
    public async Task ConfirmWithdraw_not_owner_redirects_back()
    {
        //arrange...user doesn't own 4999...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new WithdrawVm { AccountNumber = 4999, Amount = 5m };

        //act...submit...
        var res = await ctl.ConfirmWithdraw(vm) as RedirectToActionResult;

        //assert...back to withdraw...
        res!.ActionName.Should().Be("Withdraw");
    }

    [Fact]
    public async Task ConfirmWithdraw_service_throws_sets_flash_and_redirects()
    {
        //arrange...service throws (e.g. insufficient funds)...
        var ctl = BuildCtl(out var _, out var tx);
        tx.Setup(s => s.WithdrawAsync(It.IsAny<WithdrawRequest>()))
          .ThrowsAsync(new InvalidOperationException("Insufficient funds"));

        var vm = new WithdrawVm { AccountNumber = 4100, Amount = 999m };

        //act...perform...
        var res = await ctl.ConfirmWithdraw(vm) as RedirectToActionResult;

        //assert...redirect back to withdraw with flash...
        res!.ActionName.Should().Be("Withdraw");
    }

    [Fact]
    public async Task ConfirmWithdraw_success_redirects_and_calls_service()
    {
        //arrange...happy path...
        var ctl = BuildCtl(out var _, out var tx);
        tx.Setup(s => s.WithdrawAsync(It.IsAny<WithdrawRequest>()))
          .ReturnsAsync(new TransactionResult { AccountNumber = 4100, NewBalance = 90 });

        var vm = new WithdrawVm { AccountNumber = 4100, Amount = 10m, Comment = "atm" };

        //act...
        var res = await ctl.ConfirmWithdraw(vm) as RedirectToActionResult;

        //assert...redirect + correct payload...
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        tx.Verify(s => s.WithdrawAsync(It.Is<WithdrawRequest>(r =>
            r.CustomerID == 2100 &&
            r.AccountNumber == 4100 &&
            r.Amount == 10m &&
            r.Comment == "atm"
        )), Times.Once);
    }

    // -------- Transfer --------

    [Fact]
    public async Task Transfer_get_populates_accounts()
    {
        //arrange...
        var ctl = BuildCtl(out var _, out var _);

        //act...
        var res = await ctl.Transfer() as ViewResult;

        //assert...
        res.Should().NotBeNull();
        res!.Model.As<TransferVm>().Accounts.Should().HaveCount(2);
    }

    [Fact]
    public async Task Transfer_post_same_account_adds_model_error()
    {
        //arrange...same from/to should fail...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new TransferVm { FromAccountNumber = 4100, ToAccountNumber = 4100, Amount = 10m };

        //act...
        var res = await ctl.Transfer(vm) as ViewResult;

        //assert...modelstate invalid...
        res.Should().NotBeNull();
        ctl.ModelState.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Transfer_post_to_other_hides_destination_balances()
    {
        //arrange...external transfer path...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new TransferVm
        {
            FromAccountNumber = 4100,
            ToAccountNumber   = 9999,
            ToOther           = true,
            Amount            = 10m
        };

        //act...
        var res = await ctl.Transfer(vm) as ViewResult;

        //assert...confirm view with hidden dest balances...
        var outVm = res!.Model.As<TransferVm>();
        outVm.ToCurrentBalance.Should().BeNull();
        outVm.ToProjectedBalance.Should().BeNull();
        res.ViewName.Should().Be("ConfirmTransfer");
    }

    [Fact]
    public async Task ConfirmTransfer_same_account_redirects_with_flash()
    {
        //arrange...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new TransferVm { FromAccountNumber = 4100, ToAccountNumber = 4100, Amount = 10m };

        //act...
        var res = await ctl.ConfirmTransfer(vm) as RedirectToActionResult;

        //assert...back to transfer...
        res!.ActionName.Should().Be("Transfer");
    }

    [Fact]
    public async Task ConfirmTransfer_source_not_owned_redirects()
    {
        //arrange...not owner of source...
        var ctl = BuildCtl(out var _, out var _);
        var vm = new TransferVm { FromAccountNumber = 4999, ToAccountNumber = 4100, Amount = 5m };

        //act...
        var res = await ctl.ConfirmTransfer(vm) as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Transfer");
    }

    [Fact]
    public async Task ConfirmTransfer_success_redirects_and_calls_service()
    {
        //arrange...service returns both sides result...
        var ctl = BuildCtl(out var _, out var tx);
        tx.Setup(s => s.TransferAsync(It.IsAny<TransferRequest>()))
          .ReturnsAsync(new TransferResult
          {
              Source = new TransactionResult { AccountNumber = 4100, NewBalance = 90 },
              Destination = new TransactionResult { AccountNumber = 4101, NewBalance = 260 }
          });

        var vm = new TransferVm
        {
            FromAccountNumber = 4100,
            ToAccountNumber   = 4101,
            Amount            = 10m,
            Comment           = "move"
        };

        //act...
        var res = await ctl.ConfirmTransfer(vm) as RedirectToActionResult;

        //assert...redirect + payload verified...
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        tx.Verify(s => s.TransferAsync(It.Is<TransferRequest>(r =>
            r.CustomerID == 2100 &&
            r.SourceAccountNumber == 4100 &&
            r.DestinationAccountNumber == 4101 &&
            r.Amount == 10m &&
            r.Comment == "move"
        )), Times.Once);
    }
}
