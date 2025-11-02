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

public class Web_CustomerControllerTests
{
    //helper...compose controller with in-memory db + session + tempdata...
    private static CustomerController Build(out MCBA.Infrastructure.MCBADbContext db, int? customerId = null)
    {
        db = DbContextFactory.Create(nameof(Web_CustomerControllerTests) + Guid.NewGuid().ToString("N"));
        var ctl = new CustomerController(db);

        var http = new DefaultHttpContext { Session = new DummySession() };
        if (customerId.HasValue) http.Session.SetInt32("CustomerID", customerId.Value);

        ctl.ControllerContext = new ControllerContext { HttpContext = http };
        ctl.TempData = TempDataHelpers.CreateTempData(http);
        return ctl;
    }

    // -------- Index --------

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
    public async Task Index_customer_missing_sets_flash_and_redirects_home()
    {
        //arrange...session has id but db has no row...
        var ctl = Build(out var db, customerId: 42);

        //act...
        var res = await ctl.Index() as RedirectToActionResult;

        //assert...flash set and redirect home...
        res!.ActionName.Should().Be("Index");
        res.ControllerName.Should().Be("Home");
        ctl.TempData["Flash"]!.ToString().Should().Contain("Customer not found");
    }

    [Fact]
    public async Task Index_returns_profile_vm_with_accounts_sorted()
    {
        //arrange...seed customer + two accounts...
        var ctl = Build(out var db, customerId: 1001);
        db.Customers.Add(new Customer
        {
            CustomerID = 1001,
            Name = "Ada",
            TFN = "111",
            Address = "1 St",
            City = "Melbourne",
            State = "VIC",
            Postcode = "3000",
            Mobile = "0400000000"
        });
        db.Accounts.AddRange(
            new Account { AccountNumber = 4102, CustomerID = 1001, AccountType = "S", Balance = 50 },
            new Account { AccountNumber = 4101, CustomerID = 1001, AccountType = "C", Balance = 75 }
        );
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Index() as ViewResult;

        //assert...vm loaded + accounts sorted...
        res.Should().NotBeNull();
        var vm = res!.Model.As<CustomerProfileVm>();
        vm.CustomerID.Should().Be(1001);
        vm.Name.Should().Be("Ada");
        vm.Accounts.Select(a => a.AccountNumber).Should().Equal(4101, 4102);
    }

    // -------- Edit (GET) --------

    [Fact]
    public async Task Edit_get_redirects_to_login_when_session_missing()
    {
        //arrange...
        var ctl = Build(out _, customerId: null);

        //act...
        var res = await ctl.Edit() as RedirectToActionResult;

        //assert...
        res!.ActionName.Should().Be("Login");
        res.ControllerName.Should().Be("Auth");
    }

    [Fact]
    public async Task Edit_get_prefills_vm_from_db()
    {
        //arrange...seed profile...
        var ctl = Build(out var db, customerId: 7);
        db.Customers.Add(new Customer
        {
            CustomerID = 7,
            Name = "Name",
            TFN = "TFN",
            Address = "Addr",
            City = "City",
            State = "nsw",
            Postcode = "2000",
            Mobile = "0400"
        });
        await db.SaveChangesAsync();

        //act...
        var res = await ctl.Edit() as ViewResult;

        //assert...vm mirrors stored values...
        res.Should().NotBeNull();
        var vm = res!.Model.As<CustomerEditVm>();
        vm.Name.Should().Be("Name");
        vm.State.Should().Be("nsw");
    }

    // -------- Edit (POST) --------

    [Fact]
    public async Task Edit_post_invalid_model_returns_same_view()
    {
        //arrange...force model error...
        var ctl = Build(out var db, customerId: 77);
        db.Customers.Add(new Customer { CustomerID = 77, Name = "Old" });
        await db.SaveChangesAsync();

        var vm = new CustomerEditVm { Name = "" };
        ctl.ModelState.AddModelError("Name", "required");

        //act...
        var res = await ctl.Edit(vm) as ViewResult;

        //assert...
        res.Should().NotBeNull();
        res!.Model.Should().Be(vm);
    }

    [Fact]
    public async Task Edit_post_updates_fields_trims_nulls_and_uppercases_state_then_redirects()
    {
        //arrange...seed messy profile to be cleaned...
        var ctl = Build(out var db, customerId: 88);
        db.Customers.Add(new Customer
        {
            CustomerID = 88,
            Name = " Old ",
            TFN = " 111 ",
            Address = " A ",
            City = " B ",
            State = " vic ",
            Postcode = " 3000 ",
            Mobile = " 0400 "
        });
        await db.SaveChangesAsync();

        var vm = new CustomerEditVm
        {
            Name     = "  New Name  ",
            TFN      = "   ",
            Address  = "  1 Street  ",
            City     = "   ",
            State    = "  nsw  ",
            Postcode = " 2000 ",
            Mobile   = "  0411  "
        };

        //act...
        var res = await ctl.Edit(vm) as RedirectToActionResult;

        //assert...fields trimmed/uppercased/nullified and redirect...
        res.Should().NotBeNull();
        res!.ActionName.Should().Be(nameof(CustomerController.Index));

        var row = await db.Customers.SingleAsync(c => c.CustomerID == 88);
        row.Name.Should().Be("New Name");
        row.TFN.Should().BeNull();
        row.Address.Should().Be("1 Street");
        row.City.Should().BeNull();
        row.State.Should().Be("NSW");
        row.Postcode.Should().Be("2000");
        row.Mobile.Should().Be("0411");
        ctl.TempData["Flash"]!.ToString().Should().Contain("Profile updated");
    }
}
