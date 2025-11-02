using System.Threading.Tasks;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Mapping;
using MCBA.Infrastructure.Models;
using MCBA.Web.Security;
using MCBA.Web.Interface;
using Microsoft.EntityFrameworkCore;

namespace MCBA.Web.Services
{
    //simple auth service: verifies credentials and returns a lightweight customer dto...
    public class LoginService : ILoginService
    {
        private readonly MCBADbContext _db;
        public LoginService(MCBADbContext db) => _db = db;

        //try to log in with a login id + password...
        public async Task<CustomerDto?> LoginAsync(string loginId, string password)
        {
            //find the login row by its public login id...
            var login = await _db.Logins.SingleOrDefaultAsync(l => l.LoginID == loginId);
            if (login is null) return null; //no such user

            //verify the password; may also propose a new hash if the stored format is legacy/plain...
            var (ok, upgraded) = PasswordHelper.VerifyOrUpgrade(password, login.PasswordHash);
            if (!ok) return null; //bad creds

            //if we got an upgraded hash, persist it so next login uses the modern format...
            if (upgraded is not null)
            {
                login.PasswordHash = upgraded;
                await _db.SaveChangesAsync();
            }

            //load the customer row and map to dto (no tracking since read-only)...
            var cust = await _db.Customers
                .AsNoTracking()
                .SingleOrDefaultAsync(c => c.CustomerID == login.CustomerID);

            //null if somehow missing; otherwise a neat dto for the caller...
            return cust?.ToDto();
        }
    }
}
