using System.Collections.Generic;
using System.Threading.Tasks;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Interface;

// exposes balance queries and paged statement retrieval..
public interface IStatementService
{
    // verifies ownership and returns the current balance..
    Task<decimal> GetBalanceAsync(int customerId, int accountNumber);

    // returns one page of transactions and the total row count for paging..
    Task<(List<StatementRow> Rows, int TotalCount)> GetTransactionsPageAsync(
        int customerId, int accountNumber, int pageIndex, int pageSize = 4);

    // exports the full statement to a desktop text file and returns the file path..
    Task<string> ExportAllAsync(int customerId, int accountNumber);
}

