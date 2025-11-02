using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MCBA.Infrastructure;
using MCBA.Web.Filters;
using MCBA.Web.ViewModel;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Controllers;

//only authenticated customers can view/edit their profile...
[AuthorizeCustomer]
public class CustomerController : Controller
{
    private readonly MCBADbContext _db;
    public CustomerController(MCBADbContext db) => _db = db;

    //show profile summary (with accounts)...
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        //guard: if session expired, push to login...
        var customerId = HttpContext.Session.GetInt32("CustomerID");
        if (customerId is null) return RedirectToAction("Login", "Auth");

        //load the customer + their accounts in one go...
        var customer = await _db.Customers
            .Include(c => c.Accounts)
            .SingleOrDefaultAsync(c => c.CustomerID == customerId.Value);

        //if somehow missing, bail gracefully...
        if (customer is null)
        {
            TempData["Flash"] = "Customer not found.";
            return RedirectToAction("Index", "Home");
        }

        //shape data for the view (simple, read only snapshot)...
        var vm = new CustomerProfileVm
        {
            CustomerID = customer.CustomerID,
            Name       = customer.Name,
            TFN        = customer.TFN,
            Address    = customer.Address,
            City       = customer.City,
            State      = customer.State,
            Postcode   = customer.Postcode,
            Mobile     = customer.Mobile,
            Accounts   = customer.Accounts
                .OrderBy(a => a.AccountNumber)
                .Select(a => new CustomerProfileVm.AccountRow
                {
                    AccountNumber = a.AccountNumber,
                    AccountType   = a.AccountType,
                    Balance       = a.Balance
                })
                .ToList()
        };

        return View(vm);
    }

    //render the edit form prefilled with current values...
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        //must be logged in...
        var customerId = HttpContext.Session.GetInt32("CustomerID");
        if (customerId is null) return RedirectToAction("Login", "Auth");

        //grab current values to populate the form...
        var c = await _db.Customers.SingleOrDefaultAsync(x => x.CustomerID == customerId.Value);
        if (c is null) return RedirectToAction("Index");

        var vm = new CustomerEditVm
        {
            Name     = c.Name,
            TFN      = c.TFN,
            Address  = c.Address,
            City     = c.City,
            State    = c.State,
            Postcode = c.Postcode,
            Mobile   = c.Mobile
        };
        return View(vm);
    }

    //handle edit submit and persist changes...
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerEditVm vm)
    {
        //must be logged in...
        var customerId = HttpContext.Session.GetInt32("CustomerID");
        if (customerId is null) return RedirectToAction("Login", "Auth");

        //if form validation failed, show errors and keep inputs...
        if (!ModelState.IsValid) return View(vm);

        //fetch the current row again (avoid trusting client for id)...
        var c = await _db.Customers.SingleOrDefaultAsync(x => x.CustomerID == customerId.Value);
        if (c is null) return RedirectToAction("Index");

        //normalize and apply updates (trim, null if empty, uppercase state)...
        c.Name     = vm.Name.Trim();
        c.TFN      = string.IsNullOrWhiteSpace(vm.TFN) ? null : vm.TFN!.Trim();
        c.Address  = string.IsNullOrWhiteSpace(vm.Address) ? null : vm.Address!.Trim();
        c.City     = string.IsNullOrWhiteSpace(vm.City) ? null : vm.City!.Trim();
        c.State    = string.IsNullOrWhiteSpace(vm.State) ? null : vm.State!.Trim().ToUpperInvariant();
        c.Postcode = string.IsNullOrWhiteSpace(vm.Postcode) ? null : vm.Postcode!.Trim();
        c.Mobile   = string.IsNullOrWhiteSpace(vm.Mobile) ? null : vm.Mobile!.Trim();

        //save and give a friendly nudge...
        await _db.SaveChangesAsync();
        TempData["Flash"] = "Profile updated.";
        return RedirectToAction("Index");
    }
}
