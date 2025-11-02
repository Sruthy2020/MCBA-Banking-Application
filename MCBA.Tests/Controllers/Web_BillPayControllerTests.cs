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
using Xunit;

public class Web_BillPayControllerTests
{
    //helper...compose controller with db+session+tempdata...
    private static BillPayController Build(out MCBA.Infrastructure.MCBADbContext db, int? customerId = 1)
    {
        db = DbContextFactory.Create(nameof(Web_BillPayControllerTests) + Guid.NewGuid().ToString("N"));
        var ctl = new BillPayController(db);

        var http = new DefaultHttpContext { Session = new DummySession() };
        if (customerId.HasValue) http.Session.SetInt32("CustomerID", customerId.Value);

        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        ctl.TempData = TempDataHelpers.CreateTempData(http);
        return ctl;
    }

    // -------- Index --------

    [Fact]
    public async Task Index_shows_only_my_bills_and_converts_to_melbourne()
    {
        //arrange...user 99 owns 9001 with one bill...
        var ctl = Build(out var db, customerId: 99);
        db.Customers.Add(new Customer { CustomerID = 99, Name = "Me" });
        db.Accounts.Add(new Account { AccountNumber = 9001, CustomerID = 99, AccountType = "S", Balance = 0 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Water" });

        var whenUtc = new DateTime(2025, 1, 2, 10, 0, 0, DateTimeKind.Utc);
        db.BillPays.Add(new BillPay
        {
            BillPayID = 1, AccountNumber = 9001, PayeeID = 1, Amount = 12.34m,
            ScheduleTimeUtc = whenUtc, Period = 'O', Status = 'P'
        });

        //arrange...someone else’s bill should be filtered out...
        db.Customers.Add(new Customer { CustomerID = 100, Name = "Other" });
        db.Accounts.Add(new Account { AccountNumber = 8001, CustomerID = 100, AccountType = "C", Balance = 0 });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 2, AccountNumber = 8001, PayeeID = 1, Amount = 22.22m,
            ScheduleTimeUtc = whenUtc, Period = 'O', Status = 'P'
        });

        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index() as ViewResult;

        //assert...only my bill and time converted to Melbourne...
        res.Should().NotBeNull();
        var vm = res!.Model.As<BillPayIndexVm>();
        vm.Items.Should().HaveCount(1);

        var tz = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");
        var expectedLocal = TimeZoneInfo.ConvertTimeFromUtc(whenUtc, tz);
        vm.Items[0].ScheduleLocal.Should().Be(expectedLocal);
        vm.Items[0].PayeeName.Should().Be("Water");
        vm.Items[0].Amount.Should().Be(12.34m);
    }

    // -------- Create (GET) --------

    [Fact]
    public async Task Create_get_populates_dropdowns()
    {
        //arrange...seed one account+payee...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Telco" });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Create() as ViewResult;

        //assert...dropdowns populated...
        res.Should().NotBeNull();
        var vm = res!.Model.As<BillPayCreateVm>();
        vm.AccountOptions.Should().ContainSingle(o => o.Value == "1001");
        vm.PayeeOptions.Should().ContainSingle(o => o.Text == "Telco");
    }

    // -------- Create (POST) --------

    [Fact]
    public async Task Create_post_invalid_model_redisplays()
    {
        //arrange...invalid amount triggers error...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Power" });
        await db.SaveChangesAsync();

        var vm = new BillPayCreateVm { AccountNumber = 1001, PayeeID = 1, Amount = 0m };
        ctl.ModelState.AddModelError("Amount", "required");

        //act...
        var res = await ctl.Create(vm) as ViewResult;

        //assert...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
    }

    [Fact]
    public async Task Create_post_success_saves_utc_and_redirects()
    {
        //arrange...map local Melbourne to utc on save...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Insurance" });
        await db.SaveChangesAsync();

        var local = new DateTime(2025, 1, 2, 9, 0, 0);
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");
        var expectedUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz);

        var vm = new BillPayCreateVm
        {
            AccountNumber = 1001,
            PayeeID = 1,
            Amount = 15.50m,
            Period = 'O',
            ScheduleLocal = local
        };

        //act...
        var res = await ctl.Create(vm) as RedirectToActionResult;

        //assert...saved with utc and redirect to index...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(BillPayController.Index));

        var row = await db.BillPays.SingleAsync();
        row.AccountNumber.Should().Be(1001);
        row.PayeeID.Should().Be(1);
        row.Amount.Should().Be(15.50m);
        row.Status.Should().Be('P');
        row.ScheduleTimeUtc.Should().Be(expectedUtc);
    }

    // -------- Cancel --------

    [Fact]
    public async Task Cancel_blocked_shows_flash_and_redirects()
    {
        //arrange...blocked bill cannot be cancelled...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 11, AccountNumber = 1001, PayeeID = 1,
            Amount = 10, Status = 'B', Period = 'O', ScheduleTimeUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Cancel(11) as RedirectToActionResult;

        //assert...flash mentions blocked...
        res!.ActionName.Should().Be("Index");
        ctl.TempData.TryGetValue("Flash", out var flashObj).Should().BeTrue();
        var flash = flashObj as string;
        flash.Should().NotBeNull();
        flash!.Should().Contain("blocked");
    }

    [Fact]
    public async Task Cancel_happy_path_sets_C_and_redirects()
    {
        //arrange...pending bill gets cancelled...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 12, AccountNumber = 1001, PayeeID = 1,
            Amount = 10, Status = 'P', Period = 'O', ScheduleTimeUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Cancel(12) as RedirectToActionResult;

        //assert...status C in db...
        res!.ActionName.Should().Be("Index");
        var row = await db.BillPays.FindAsync(12);
        row.Should().NotBeNull();
        row!.Status.Should().Be('C');
    }

    // -------- Retry --------

    [Fact]
    public async Task Retry_blocked_shows_flash()
    {
        //arrange...blocked cannot retry...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 13, AccountNumber = 1001, PayeeID = 1,
            Amount = 10, Status = 'B', Period = 'O', ScheduleTimeUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Retry(13) as RedirectToActionResult;

        //assert...flash mentions blocked...
        res!.ActionName.Should().Be("Index");
        ctl.TempData.TryGetValue("Flash", out var flashObj).Should().BeTrue();
        var flash = flashObj as string;
        flash.Should().NotBeNull();
        flash!.Should().Contain("blocked");
    }

    [Fact]
    public async Task Retry_only_failed_can_retry()
    {
        //arrange...pending cannot be retried...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 14, AccountNumber = 1001, PayeeID = 1,
            Amount = 10, Status = 'P', Period = 'O', ScheduleTimeUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Retry(14) as RedirectToActionResult;

        //assert...flash explains rule...
        res!.ActionName.Should().Be("Index");
        ctl.TempData["Flash"]!.ToString().Should().Contain("Only failed bills");
    }

    [Fact]
    public async Task Retry_success_sets_pending_clears_error_and_schedules_now()
    {
        //arrange...failed bill becomes pending with new schedule and no error...
        var ctl = Build(out var db, customerId: 1);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
        db.BillPays.Add(new BillPay
        {
            BillPayID = 15, AccountNumber = 1001, PayeeID = 1,
            Amount = 10, Status = 'F', Period = 'O',
            Error = "last time failed", ScheduleTimeUtc = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        //act...
        var before = DateTime.UtcNow;
        var res = await ctl.Retry(15) as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Index");
        var row = await db.BillPays.FindAsync(15);
        row!.Status.Should().Be('P');
        row.Error.Should().BeNull();
        row.ScheduleTimeUtc.Should().BeOnOrAfter(before);
    }

    // -------- Session guards --------

    [Fact]
    public async Task Index_redirects_to_login_when_session_missing()
    {
        //arrange...no customer id in session...
        var ctl = Build(out var _, customerId: null);

        //act...
        var res = await ctl.Index() as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Login");
        res.ControllerName.Should().Be("Auth");
    }

    [Fact]
    public async Task Create_get_redirects_when_session_missing()
    {
        //arrange...no session...
        var ctl = Build(out var _, customerId: null);

        //act...
        var res = await ctl.Create() as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Login");
    }
}
