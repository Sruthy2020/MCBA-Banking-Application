using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCBA.Infrastructure;
using MCBA.Web.Filters;
using MCBA.Web.ViewModel;

namespace MCBA.Web.Controllers
{
    //only logged in customers can view/manage their scheduled bills...
    [AuthorizeCustomer]
    public class BillPayController : Controller
    {
        private readonly MCBADbContext _db;
        public BillPayController(MCBADbContext db) => _db = db;

        //list all your scheduled bills (converted to melbourne time)...
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            //guard: if the session is gone, push to login...
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //we show times in melbourne so it matches what the user expects...
            var timezone = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");

            //pull bills for this customer only + include payee/account so we can render names cleanly...
            var rows = await _db.BillPays
                .Include(b => b.Payee)
                .Include(b => b.Account)
                .Where(b => b.Account!.CustomerID == customerId.Value)
                .OrderBy(b => b.ScheduleTimeUtc)
                .Select(b => new
                {
                    b.BillPayID,
                    b.AccountNumber,
                    PayeeName = b.Payee!.Name,
                    b.Amount,
                    b.ScheduleTimeUtc,
                    b.Period,
                    b.Status,
                    b.Error
                })
                .ToListAsync();

            //shape into the vm the view expects, converting utc→local for display...
            var vm = new BillPayIndexVm
            {
                Items = rows.Select(r => new BillPayIndexVm.Row
                {
                    BillPayID     = r.BillPayID,
                    AccountNumber = r.AccountNumber,
                    PayeeName     = r.PayeeName,
                    Amount        = r.Amount,
                    ScheduleLocal = TimeZoneInfo.ConvertTimeFromUtc(r.ScheduleTimeUtc, timezone),
                    Period        = r.Period,
                    Status        = r.Status,
                    Error         = r.Error
                }).ToList()
            };

            return View(vm);
        }

        //render the create bill form with account/payee dropdowns...
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            var vm = new BillPayCreateVm();
            await PopulateOptionsAsync(vm, customerId.Value);
            return View(vm);
        }

        //handle create bill submit...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BillPayCreateVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //if validation failed, refill dropdowns and redisplay...
            if (!ModelState.IsValid)
            {
                await PopulateOptionsAsync(vm, customerId.Value);
                return View(vm);
            }

            //double check the account belongs to this customer...
            var acct = await _db.Accounts
                .SingleOrDefaultAsync(a => a.AccountNumber == vm.AccountNumber && a.CustomerID == customerId.Value);

            if (acct is null)
            {
                ModelState.AddModelError(nameof(vm.AccountNumber), "Invalid account.");
                await PopulateOptionsAsync(vm, customerId.Value);
                return View(vm);
            }

            //convert the user’s local time to utc for storage...
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");
            var scheduleUtc = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(vm.ScheduleLocal, DateTimeKind.Unspecified), tz);

            //add the bill in pending state (status 'P')...
            _db.BillPays.Add(new Infrastructure.Entities.BillPay
            {
                AccountNumber   = vm.AccountNumber,
                PayeeID         = vm.PayeeID,
                Amount          = vm.Amount,
                ScheduleTimeUtc = scheduleUtc,
                Period          = vm.Period,
                Status          = 'P',
                Error           = null
            });

            await _db.SaveChangesAsync();
            TempData["Flash"] = "Bill scheduled.";
            return RedirectToAction("Index");
        }

        //cancel a scheduled bill (unless the bank blocked it)...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //make sure this bill belongs to the logged-in customer...
            var bp = await _db.BillPays
                .Include(b => b.Account)
                .SingleOrDefaultAsync(b => b.BillPayID == id && b.Account!.CustomerID == customerId.Value);

            if (bp is null) return RedirectToAction("Index");

            //blocked bills (status 'B') are locked by admin/bank...
            if (bp.Status == 'B')
            {
                TempData["Flash"] = "This bill is blocked by the bank and cannot be changed.";
                return RedirectToAction("Index");
            }

            //flip to cancelled and clear any previous error text...
            bp.Status = 'C';
            bp.Error = null;
            await _db.SaveChangesAsync();

            TempData["Flash"] = "Scheduled bill cancelled.";
            return RedirectToAction("Index");
        }

        //retry a failed bill (status must be 'F')...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Retry(int id)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            var bp = await _db.BillPays
                .Include(b => b.Account)
                .SingleOrDefaultAsync(b => b.BillPayID == id && b.Account!.CustomerID == customerId.Value);

            if (bp is null) return RedirectToAction("Index");

            //can’t retry blocked items...
            if (bp.Status == 'B')
            {
                TempData["Flash"] = "This bill is blocked by the bank and cannot be retried.";
                return RedirectToAction("Index");
            }

            //only failed bills can be retried...
            if (bp.Status != 'F')
            {
                TempData["Flash"] = "Only failed bills can be retried.";
                return RedirectToAction("Index");
            }

            //reset to pending, clear the error, and schedule for asap (now)...
            bp.Status = 'P';
            bp.Error = null;
            bp.ScheduleTimeUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Flash"] = "Retry scheduled.";
            return RedirectToAction("Index");
        }

        //---------- helper ----------
        //populate dropdowns for accounts (owned by this customer) and all payees...
        private async Task PopulateOptionsAsync(BillPayCreateVm vm, int customerId)
        {
            //accounts dropdown: show number + friendly account type...
            vm.AccountOptions = await _db.Accounts
                .Where(a => a.CustomerID == customerId)
                .OrderBy(a => a.AccountNumber)
                .Select(a => new SelectListItem
                {
                    Value = a.AccountNumber.ToString(),
                    Text  = $"{a.AccountNumber} ({(a.AccountType == "S" ? "Savings" : "Checking")})"
                })
                .ToListAsync();

            //payees dropdown: simple name list...
            vm.PayeeOptions = await _db.Payees
                .OrderBy(p => p.Name)
                .Select(p => new SelectListItem
                {
                    Value = p.PayeeID.ToString(),
                    Text  = p.Name
                })
                .ToListAsync();
        }
    }
}
