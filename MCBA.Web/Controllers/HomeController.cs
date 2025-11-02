using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCBA.Web.Filters;
using MCBA.Infrastructure;
using MCBA.Web.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace MCBA.Web.Controllers
{
    //only logged in customers can see the dashboard...
    [AuthorizeCustomer]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly MCBADbContext _db;

        public HomeController(ILogger<HomeController> logger, MCBADbContext db)
        {
            _logger = logger;
            _db = db;
        }

        //dashboard landing: show accounts, totals, and last activity...
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            //guard: if session is gone, bounce to login...
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null)
                return RedirectToAction("Login", "Auth");

            //pull all accounts for this customer (ordered for a stable ui)...
            var accounts = await _db.Accounts
                .Where(a => a.CustomerID == customerId.Value)
                .OrderBy(a => a.AccountNumber)
                .Select(a => new AccountSummaryVm
                {
                    AccountNumber = a.AccountNumber,
                    AccountType   = a.AccountType.ToString(), //works for char or string enums
                    Balance       = a.Balance
                })
                .ToListAsync();

            //figure out the most recent transaction time across all those accounts...
            DateTime? lastUtc = null;
            if (accounts.Count > 0)
            {
                var accNums = accounts.Select(a => a.AccountNumber).ToList();

                //query only once: sort by time desc and take top timestamp...
                lastUtc = await _db.Transactions
                    .Where(t => accNums.Contains(t.AccountNumber))
                    .OrderByDescending(t => t.TransactionTimeUtc)
                    .Select(t => (DateTime?)t.TransactionTimeUtc)
                    .FirstOrDefaultAsync();
            }

            //assemble the view model: totals, list, and last activity...
            var vm = new HomeDashboardVm
            {
                CustomerID      = customerId.Value,
                Accounts        = accounts,
                TotalBalance    = accounts.Sum(a => a.Balance),
                LastActivityUtc = lastUtc
            };

            return View(vm);
        }

        //simple privacy page (static content)...
        [HttpGet]
        public IActionResult Privacy() => View();

        //fallback error page with request id for troubleshooting...
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
