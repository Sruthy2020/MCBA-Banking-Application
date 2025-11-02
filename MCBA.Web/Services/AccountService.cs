using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Models;
using MCBA.Infrastructure.Mapping;
using MCBA.Web.Interface;
using Microsoft.EntityFrameworkCore;

namespace MCBA.Web.Services
{
    //lightweight account service for reading account data...
    public class AccountService : IAccountService
    {
        private readonly MCBADbContext _db;
        public AccountService(MCBADbContext db) => _db = db;

        //get all accounts for a given customer as simple dtos...
        public async Task<List<AccountDto>> GetAccountsForCustomerAsync(int customerId)
        {
            //query only what we need, no tracking since this is read-only...
            var accounts = await _db.Accounts
                .AsNoTracking()
                .Where(a => a.CustomerID == customerId)
                .OrderBy(a => a.AccountNumber) //stable ordering for ui
                .ToListAsync();

            //map entities→dtos (extension method keeps controller clean)...
            return accounts.Select(a => a.ToDto()).ToList();
        }

        //quick existence check by account number (used for validation)...
        public Task<bool> AccountExistsAsync(int accountNumber) =>
            _db.Accounts.AsNoTracking().AnyAsync(a => a.AccountNumber == accountNumber);
    }
}
