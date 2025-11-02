using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MCBA.Infrastructure;
using MCBA.Web.Interface;
using MCBA.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace MCBA.Web.Services;

//statement service: reads balances/transactions and can export a txt file...
public class StatementService : IStatementService
{
    private readonly MCBADbContext _db;
    public StatementService(MCBADbContext db) => _db = db;

    //get the current balance for an account you own...
    public async Task<decimal> GetBalanceAsync(int customerId, int accountNumber)
    {
        //make sure the account exists and belongs to this customer...
        var acct = await _db.Accounts
            .SingleOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == customerId);

        if (acct is null) throw new InvalidOperationException("Account not found or not owned by customer.");

        return acct.Balance;
    }

    //get a single page of transactions for an account (newest first)...
    public async Task<(List<StatementRow> Rows, int TotalCount)> GetTransactionsPageAsync(
        int customerId, int accountNumber, int pageIndex, int pageSize = 10)
    {
        //ownership check up front (fail fast)...
        var owned = await _db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber && a.CustomerID == customerId);
        if (!owned) throw new InvalidOperationException("Account not found or not owned by customer.");

        //base query scoped to this account...
        var baseQuery = _db.Transactions.Where(t => t.AccountNumber == accountNumber);

        //total before paging (for ui pagination controls)...
        var total = await baseQuery.CountAsync();

        //pull the page (descending by time) and project directly to the row dto...
        var items = await baseQuery
            .OrderByDescending(t => t.TransactionTimeUtc)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .Select(t => new StatementRow
            {
                TransactionID = t.TransactionID,
                TransactionType = t.TransactionType,
                AccountNumber = t.AccountNumber,
                DestinationAccountNumber = t.DestinationAccountNumber,
                Amount = t.Amount,
                Comment = t.Comment,
                TransactionTimeUtc = t.TransactionTimeUtc
            })
            .ToListAsync();

        return (items, total);
    }

    //export all transactions for an account to a .txt file and return the file path...
    public async Task<string> ExportAllAsync(int customerId, int accountNumber)
    {
        //ownership check (don’t leak data)...
        var owned = await _db.Accounts.AnyAsync(a => a.AccountNumber == accountNumber && a.CustomerID == customerId);
        if (!owned) throw new InvalidOperationException("Account not found or not owned by customer.");

        //grab everything oldest→newest so the file reads chronologically...
        var rows = await _db.Transactions
            .Where(t => t.AccountNumber == accountNumber)
            .OrderBy(t => t.TransactionTimeUtc)
            .ToListAsync();

        //try desktop first; fall back to current dir if we can’t resolve it...
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        if (string.IsNullOrWhiteSpace(desktop))
            desktop = Directory.GetCurrentDirectory();

        var path = Path.Combine(desktop, $"TransactionHistory_Account_{accountNumber}.txt");

        //write a super simple, human readable table...
        using var sw = new StreamWriter(path, false, Encoding.UTF8);

        //header block with a separator for readability...
        sw.WriteLine("Transaction History");
        sw.WriteLine($"Account: {accountNumber}");
        sw.WriteLine($"Exported: {DateTime.Now.ToString("dd/MM/yyyy hh:mm tt", CultureInfo.InvariantCulture)}");
        sw.WriteLine(new string('-', 72));

        //each line: id, type, source, dest, amount, local time, comment...
        foreach (var t in rows)
        {
            //convert utc→local for the reader’s convenience...
            var when = t.TransactionTimeUtc.ToLocalTime()
                .ToString("dd/MM/yyyy hh:mm tt", CultureInfo.InvariantCulture);

            //destination can be empty for some txn types...
            var dest = t.DestinationAccountNumber?.ToString() ?? "";

            //basic fixed-width columns for alignment...
            sw.WriteLine($"{t.TransactionID,6}  {t.TransactionType}  {t.AccountNumber,8}  {dest,8}  {t.Amount,10:0.00}  {when}  {t.Comment}");
        }

        //hand back where we put the file so the caller can show a link/toast...
        return path;
    }
}
