using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Entities;
using MCBA.Web.Filters;
using MCBA.Web.ViewModel;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Controllers
{
    //only logged-in customers can add payees...
    [AuthorizeCustomer]
    public class PayeeController : Controller
    {
        private readonly MCBADbContext _db;
        public PayeeController(MCBADbContext db) => _db = db;

        //render the empty create form (optionally remember where to go back to)...
        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
            => View(new PayeeCreateVm { ReturnUrl = returnUrl });

        //handle form submit: validate, save, and redirect...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PayeeCreateVm vm)
        {
            //if validation failed, just redisplay with errors...
            if (!ModelState.IsValid) return View(vm);

            //create the entity from the vm (normalize casing/whitespace)...
            _db.Payees.Add(new Payee
            {
                Name     = vm.Name.Trim(),
                Address  = vm.Address.Trim(),
                City     = vm.City.Trim(),
                State    = vm.State.Trim().ToUpperInvariant(),
                Postcode = vm.Postcode.Trim(),
                Phone    = vm.Phone.Trim()
            });

            //persist to db...
            await _db.SaveChangesAsync();

            //friendly feedback...
            TempData["Flash"] = "Payee added.";

            //if caller gave us a safe local return url, go back there...
            if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            //otherwise, nudge them to bill creation (common next step)...
            return RedirectToAction("Create", "BillPay");
        }
    }
}
