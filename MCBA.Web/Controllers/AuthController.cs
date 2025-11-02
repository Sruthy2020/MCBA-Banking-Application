using Microsoft.AspNetCore.Mvc;
using MCBA.Web.Interface;
using MCBA.Infrastructure.Models;
using MCBA.Infrastructure;
using Microsoft.EntityFrameworkCore;
using MCBA.Web.Security;
using MCBA.Web.ViewModel;

namespace MCBA.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly ILoginService _login;
        private readonly MCBADbContext _db;

        public AuthController(ILoginService login, MCBADbContext db)
        {
            _login = login;
            _db = db;
        }

        //show the empty login form...
        [HttpGet]
        public IActionResult Login() => View(new LoginVm());

        //handle login submit...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVm vm)
        {
            //if model binding/validation failed, just show the same page with errors...
            if (!ModelState.IsValid) return View(vm);

            //ask the login service to verify creds (should handle hashing/lookup under the hood)...
            var customer = await _login.LoginAsync(vm.LoginID, vm.Password);

            //if null, either id or password is wrong — keep the message generic...
            if (customer is null)
            {
                ModelState.AddModelError("", "Invalid Login ID or password.");
                return View(vm);
            }

            //cool, user is legit stash the essentials in session for later requests...
            HttpContext.Session.SetInt32("CustomerID", customer.CustomerID);
            HttpContext.Session.SetString("Name", customer.Name ?? string.Empty);

            //kick them to the home page...
            return RedirectToAction("Index", "Home");
        }

        //logout: clear session and send back to login...
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        //render change password form (must be logged in)...
        [HttpGet]
        public IActionResult ChangePassword()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login");
            return View(new ChangePasswordVm());
        }

        //handle change password submit...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordVm vm)
        {
            //must be logged in to change password...
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login");

            //if form validation failed, redisplay with messages...
            if (!ModelState.IsValid) return View(vm);

            //grab their login row (this holds the password hash)...
            var login = await _db.Logins.SingleOrDefaultAsync(l => l.CustomerID == customerId.Value);
            if (login is null)
            {
                //weird edge case: user session says logged in but no login row found...
                ModelState.AddModelError("", "Login not found.");
                return View(vm);
            }

            //verify the current password (and upgrade hash if needed)...
            var (ok, _) = PasswordHelper.VerifyOrUpgrade(vm.CurrentPassword, login.PasswordHash);
            if (!ok)
            {
                //don’t leak detail; just say current password is wrong...
                ModelState.AddModelError(nameof(vm.CurrentPassword), "Current password is incorrect.");
                return View(vm);
            }

            //new password must actually be new...
            if (vm.CurrentPassword == vm.NewPassword)
            {
                ModelState.AddModelError(nameof(vm.NewPassword), "New password must be different to the current password.");
                return View(vm);
            }

            //hash and save the new password...
            login.PasswordHash = PasswordHelper.Hash(vm.NewPassword);
            await _db.SaveChangesAsync();

            //nice and simple feedback, then bounce to customer dashboard...
            TempData["Flash"] = "Password changed successfully.";
            return RedirectToAction("Index", "Customer");
        }
    }
}
