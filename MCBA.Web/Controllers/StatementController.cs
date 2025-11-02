using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MCBA.Web.Filters;
using MCBA.Web.Interface;
using MCBA.Infrastructure.Models;
using MCBA.Web.Services;
using MCBA.Web.ViewModel;
using MCBA.Infrastructure;

namespace MCBA.Web.Controllers;

//only logged-in customers can view statements...
[AuthorizeCustomer]
public class StatementController : Controller
{
    private readonly IStatementService _stmt;
    private readonly MCBADbContext _db;

    public StatementController(IStatementService stmt, MCBADbContext db)
    {
        _stmt = stmt;
        _db = db;
    }

    //show paged statement for a selected account...
    [HttpGet]
    public async Task<IActionResult> Index(int? accountNumber, int page = 1)
    {
        //guard: must be logged in...
        var customerId = HttpContext.Session.GetInt32("CustomerID");
        if (customerId is null) return RedirectToAction("Login", "Auth");

        //load all accounts owned by this customer (ordered for stable ui)...
        var accounts = await _db.Accounts
            .Where(a => a.CustomerID == customerId.Value)
            .OrderBy(a => a.AccountNumber)
            .ToListAsync();

        //if they somehow have none, bounce to home with a heads-up...
        if (accounts.Count == 0)
        {
            TempData["Flash"] = "No accounts found.";
            return RedirectToAction("Index", "Home");
        }

        //pick the requested account or default to the first one...
        var selectedAcc = accounts.FirstOrDefault(a => a.AccountNumber == accountNumber)
                       ?? accounts.First();

        //friendly account type name for display...
        var typeName = selectedAcc.AccountType == "S" ? "Savings" : "Checking";

        //build the account dropdown options...
        var options = accounts.Select(a => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = a.AccountNumber.ToString(),
            Text = $"{a.AccountNumber} - {(a.AccountType == "S" ? "Savings" : "Checking")} ({a.Balance:C})",
            Selected = a.AccountNumber == selectedAcc.AccountNumber
        }).ToList();

        //simple paging setup...
        const int pageSize = 4;
        page = Math.Max(1, page);

        //ask the statement service for a single page of transactions...
        var (rows, total) = await _stmt.GetTransactionsPageAsync(
            customerId.Value, selectedAcc.AccountNumber, pageIndex: page - 1, pageSize: pageSize);

        //compute total pages and clamp page if needed...
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        //available balance: for checking add overdraft (e.g., $500), savings is just balance...
        decimal available = selectedAcc.AccountType == "C"
            ? selectedAcc.Balance + 500m
            : selectedAcc.Balance;

        //shape everything for the view...
        var vm = new StatementVm
        {
            AccountNumber = selectedAcc.AccountNumber,
            AccountTypeName = typeName,
            CurrentBalance = selectedAcc.Balance,
            AvailableBalance = available, //👈 use computed value
            AccountOptions = options,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            Transactions = rows.Select(t => new StatementVm.TransactionRow
            {
                TransactionID = t.TransactionID,
                TransactionType = t.TransactionType,
                AccountNumber = t.AccountNumber,
                DestinationAccountNumber = t.DestinationAccountNumber,
                Amount = (t.TransactionType == 'W' || t.TransactionType == 'S') ? -t.Amount : t.Amount, //withdrawal/fee negative, others positive
                Comment = t.Comment,
                TransactionTimeUtc = t.TransactionTimeUtc
            }).ToList()
        };

        return View(vm);
    }

    //export a plain-text statement for an account (most-recent first)...
    [HttpGet]
    public async Task<IActionResult> ExportText(int accountNumber)
    {
        //must be logged in...
        var customerId = HttpContext.Session.GetInt32("CustomerID");
        if (customerId is null) return RedirectToAction("Login", "Auth");

        //ensure the account belongs to the current customer...
        var owned = await _db.Accounts
            .AnyAsync(a => a.CustomerID == customerId.Value && a.AccountNumber == accountNumber);
        if (!owned) return NotFound("Account not found.");

        //pull transactions for this account (no tracking, newest first)...
        var txns = await _db.Transactions
            .AsNoTracking()
            .Where(t => t.AccountNumber == accountNumber)
            .OrderByDescending(t => t.TransactionTimeUtc)
            .ToListAsync();

        //map to the minimal row type used by the formatter...
        var rows = txns.Select(t => new StatementRow
        {
            TransactionID            = t.TransactionID,
            TransactionType          = t.TransactionType,
            AccountNumber            = t.AccountNumber,
            DestinationAccountNumber = t.DestinationAccountNumber,
            Amount                   = (t.TransactionType == 'W' || t.TransactionType == 'S') ? -t.Amount : t.Amount,
            Comment                  = t.Comment,
            TransactionTimeUtc       = t.TransactionTimeUtc
        });

        //build a simple text table and return it as a file download...
        var body = StatementFormatting.BuildTable(rows);
        var filename = $"statement_{accountNumber}_{DateTime.UtcNow:yyyyMMddHHmmss}.txt";
        return File(System.Text.Encoding.UTF8.GetBytes(body), "text/plain", filename);
    }
}
