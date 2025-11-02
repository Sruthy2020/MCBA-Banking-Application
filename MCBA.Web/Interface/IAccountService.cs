using System.Collections.Generic;
using System.Threading.Tasks;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Interface;

// provides account lookups for a given customer..
public interface IAccountService
{
    // returns all accounts owned by the customer..
    Task<List<AccountDto>> GetAccountsForCustomerAsync(int customerId);

    Task<bool> AccountExistsAsync(int accountNumber);
}
