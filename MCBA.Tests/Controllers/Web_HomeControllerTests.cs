using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Controllers;
using MCBA.Web.ViewModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class Web_HomeControllerTests
{
    //helper...home with logger+db+session...
    private static HomeController Build(out MCBA.Infrastructure.MCBADbContext db, int? customerId = null)
    {
        db = DbContextFactory.Create(nameof(Web_HomeControllerTests) + Guid.NewGuid().ToString("N"));
        var logger = NullLogger<HomeController>.Instance;
        var ctl = new HomeController(logger, db);

        var http = new DefaultHttpContext { Session = new DummySession() };
        if (customerId.HasValue) http.Session.SetInt32("CustomerID", customerId.Value);

        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        return ctl;
    }

    [Fact]
    public async Task Index_redirects_to_login_when_session_missing()
    {
        //arrange...no session...
        var ctl = Build(out _, customerId: null);

        //act...
        var res = await ctl.Index() as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Login");
        res.ControllerName.Should().Be("Auth");
    }

    [Fact]
    public async Task Index_with_accounts_returns_sorted_accounts_total_and_last_activity()
    {
        //arrange...two owned accounts and one foreign...
        var ctl = Build(out var db, customerId: 2100);
        db.Customers.Add(new Customer { CustomerID = 2100, Name = "Ada" });
        db.Accounts.AddRange(
            new Account { AccountNumber = 4102, CustomerID = 2100, AccountType = "S", Balance = 150m },
            new Account { AccountNumber = 4101, CustomerID = 2100, AccountType = "C", Balance = 50m },
            new Account { AccountNumber = 5000, CustomerID = 9999, AccountType = "S", Balance = 999m }
        );

        //arrange...txns for owned accounts plus one foreign...
        var t1 = new Transaction
        {
            TransactionID = 1,
            AccountNumber = 4101,
            TransactionType = 'D',
            Amount = 10m,
            TransactionTimeUtc = new DateTime(2025, 1, 2, 10, 0, 0, DateTimeKind.Utc)
        };

        var t2 = new Transaction
        {
            TransactionID = 2,
            AccountNumber = 4102,
            TransactionType = 'D',
            Amount = 20m,
            TransactionTimeUtc = new DateTime(2025, 1, 3, 9, 0, 0, DateTimeKind.Utc)
        };

        var tOther = new Transaction
        {
            TransactionID = 3,
            AccountNumber = 5000,
            TransactionType = 'D',
            Amount = 99m,
            TransactionTimeUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        db.Transactions.AddRange(t1, t2, tOther);
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index() as ViewResult;

        //assert...sorted list, total, last activity across only owned accounts...
        res.Should().NotBeNull();
        var vm = res!.Model.As<HomeDashboardVm>();
        vm.Accounts.Select(a => a.AccountNumber).Should().Equal(4101, 4102);
        vm.TotalBalance.Should().Be(200m);
        vm.LastActivityUtc.Should().Be(t2.TransactionTimeUtc);
        vm.CustomerID.Should().Be(2100);
    }

    [Fact]
    public async Task Index_with_no_accounts_returns_zero_total_and_null_last_activity()
    {
        //arrange...customer with no accounts...
        var ctl = Build(out var db, customerId: 42);
        db.Customers.Add(new Customer { CustomerID = 42, Name = "n" });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index() as ViewResult;

        //assert...
        res.Should().NotBeNull();
        var vm = res!.Model.As<HomeDashboardVm>();
        vm.Accounts.Should().BeEmpty();
        vm.TotalBalance.Should().Be(0m);
        vm.LastActivityUtc.Should().BeNull();
    }

    [Fact]
    public void Privacy_returns_view()
    {
        //arrange...
        var ctl = Build(out _);

        //act...
        var res = ctl.Privacy() as ViewResult;

        //assert...
        res.Should().NotBeNull();
    }

    [Fact]
    public void Error_returns_view_with_request_id()
    {
        //arrange...
        var ctl = Build(out _);

        //act...
        var res = ctl.Error() as ViewResult;

        //assert...error vm has request id...
        res.Should().NotBeNull();
        var vm = res!.Model.As<ErrorViewModel>();
        vm.RequestId.Should().NotBeNullOrEmpty();
    }
}
