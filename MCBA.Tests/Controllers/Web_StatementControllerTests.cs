using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Controllers;
using MCBA.Web.Services;
using MCBA.Web.ViewModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class Web_StatementControllerTests
{
    //helper...compose statement controller with service+db+session...
    private static StatementController Build(
        out MCBA.Infrastructure.MCBADbContext db,
        int? customerId = 1)
    {
        db = DbContextFactory.Create(nameof(Web_StatementControllerTests) + Guid.NewGuid().ToString("N"));
        var svc = new StatementService(db);
        var ctl = new StatementController(svc, db);

        var http = new DefaultHttpContext { Session = new DummySession() };
        if (customerId.HasValue) http.Session.SetInt32("CustomerID", customerId.Value);

        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        ctl.TempData = TempDataHelpers.CreateTempData(http);
        return ctl;
    }

    [Fact]
    public async Task ExportText_returns_file_with_rows()
    {
        //arrange...seed one txn...
        var db = DbContextFactory.Create(nameof(ExportText_returns_file_with_rows));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        db.Transactions.Add(new Transaction
        {
            AccountNumber = 1001,
            TransactionType = 'D',
            Amount = 10,
            TransactionTimeUtc = System.DateTime.UtcNow,
            Comment = "hi"
        });
        await db.SaveChangesAsync();

        var ctl = new StatementController(new StatementService(db), db);
        var http = new DefaultHttpContext { Session = new DummySession() };
        http.Session.SetInt32("CustomerID", 1);
        ctl.ControllerContext = new ControllerContext { HttpContext = http };

        //act...
        var res = await ctl.ExportText(1001) as FileContentResult;

        //assert...plain text with headers and content...
        res.Should().NotBeNull();
        var text = Encoding.UTF8.GetString(res!.FileContents);
        text.Should().Contain("TxnID");
        text.Should().Contain("Type");
        text.Should().Contain("1001");
        text.Should().Contain("hi");
        res.ContentType.Should().Be("text/plain");
    }

    [Fact]
    public async Task Index_redirects_to_login_when_session_missing()
    {
        //arrange...no session...
        var ctl = Build(out _, customerId: null);

        //act...
        var res = await ctl.Index(null) as RedirectToActionResult;

        //assert...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Login");
        res.ControllerName.Should().Be("Auth");
    }

    [Fact]
    public async Task Index_no_accounts_sets_flash_and_redirects_home()
    {
        //arrange...customer with zero accounts...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index(null) as RedirectToActionResult;

        //assert...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        ctl.TempData["Flash"]!.ToString().Should().Contain("No accounts");
    }

    [Fact]
    public async Task Index_defaults_to_first_account_and_populates_options()
    {
        //arrange...two accounts -> first by number becomes selected...
        var ctl = Build(out var db, customerId: 7);
        db.Customers.Add(new Customer { CustomerID = 7, Name = "n" });
        db.Accounts.AddRange(
            new Account { AccountNumber = 7002, CustomerID = 7, AccountType = "S", Balance = 10m },
            new Account { AccountNumber = 7001, CustomerID = 7, AccountType = "C", Balance = 20m }
        );
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index(null) as ViewResult;

        //assert...7001 selected and options rendered with type label...
        res.Should().NotBeNull();
        var vm = res!.Model.As<StatementVm>();
        vm.AccountNumber.Should().Be(7001);
        vm.AccountOptions.Should().HaveCount(2);
        vm.AccountOptions.Single(o => o.Selected).Value.Should().Be("7001");
        (vm.AccountOptions[0].Text.Contains("Savings") || vm.AccountOptions[0].Text.Contains("Checking")).Should().BeTrue();
    }

    [Fact]
    public async Task Index_paging_works_and_clamps_page()
    {
        //arrange...5 txns -> 2 pages (page size 4)...
        var ctl = Build(out var db, customerId: 2);
        db.Customers.Add(new Customer { CustomerID = 2, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 2001, CustomerID = 2, AccountType = "S", Balance = 123m });

        for (int i = 0; i < 5; i++)
        {
            db.Transactions.Add(new Transaction
            {
                AccountNumber = 2001,
                TransactionType = 'D',
                Amount = 1 + i,
                TransactionTimeUtc = new DateTime(2025, 1, 1).AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();

        //act...page 2 then an out-of-range page...
        var res = await ctl.Index(2001, page: 2) as ViewResult;
        var vm = res!.Model.As<StatementVm>();
        vm.Page.Should().Be(2);
        vm.TotalPages.Should().Be(2);
        vm.Transactions.Should().HaveCount(1);

        res = await ctl.Index(2001, page: 999) as ViewResult;
        vm = res!.Model.As<StatementVm>();
        vm.Page.Should().Be(2);
    }

    [Fact]
    public async Task Index_available_balance_for_checking_includes_overdraft()
    {
        //arrange...checking account should show overdraft limit...
        var ctl = Build(out var db, customerId: 3);
        db.Customers.Add(new Customer { CustomerID = 3, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 3001, CustomerID = 3, AccountType = "C", Balance = 100m });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index(3001) as ViewResult;

        //assert...available includes overdraft...
        res.Should().NotBeNull();
        var vm = res!.Model.As<StatementVm>();
        vm.CurrentBalance.Should().Be(100m);
        vm.AvailableBalance.Should().Be(600m);
        vm.AccountTypeName.Should().Be("Checking");
    }

    [Fact]
    public async Task Index_maps_amount_signs_D_positive_W_and_S_negative()
    {
        //arrange...seed three transactions...
        var ctl = Build(out var db, customerId: 4);
        db.Customers.Add(new Customer { CustomerID = 4, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 4001, CustomerID = 4, AccountType = "S", Balance = 0m });

        db.Transactions.AddRange(
            new Transaction { AccountNumber = 4001, TransactionType = 'D', Amount = 10m, TransactionTimeUtc = DateTime.UtcNow },
            new Transaction { AccountNumber = 4001, TransactionType = 'W', Amount = 7m,  TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-1) },
            new Transaction { AccountNumber = 4001, TransactionType = 'S', Amount = 3m,  TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-2) }
        );
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index(4001) as ViewResult;

        //assert...sign mapping by type...
        res.Should().NotBeNull();
        var vm = res!.Model.As<StatementVm>();
        vm.Transactions.Should().HaveCountGreaterOrEqualTo(3);

        var d = vm.Transactions.Single(t => t.TransactionType == 'D');
        var w = vm.Transactions.Single(t => t.TransactionType == 'W');
        var s = vm.Transactions.Single(t => t.TransactionType == 'S');

        d.Amount.Should().BePositive();
        w.Amount.Should().BeNegative();
        s.Amount.Should().BeNegative();
    }

    [Fact]
    public async Task ExportText_not_owned_account_returns_NotFound()
    {
        //arrange...account belongs to someone else...
        var ctl = Build(out var db, customerId: 5);
        db.Customers.Add(new Customer { CustomerID = 5, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 5555, CustomerID = 999, AccountType = "S", Balance = 0m });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.ExportText(5555);

        //assert...not found with message...
        res.Should().BeOfType<NotFoundObjectResult>();
        var notFound = (NotFoundObjectResult)res;
        notFound.Value!.ToString()!.Should().Contain("Account not found");
    }
}
