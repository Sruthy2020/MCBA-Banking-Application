using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MCBA.Web.Filters;
using MCBA.Web.Interface;
using MCBA.Web.ViewModel;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Controllers
{
    //only logged in customers can hit these actions...
    [AuthorizeCustomer]
    public class AccountController : Controller
    {
        private readonly IAccountService _accounts;
        private readonly ITransactionService _tx;

        public AccountController(IAccountService accounts, ITransactionService tx)
        {
            _accounts = accounts;
            _tx = tx;
        }

        //build the <select> list for account dropdowns...
        //we show "4100 : Savings/Checking - $Balance".
        private async Task<List<SelectListItem>> LoadAccountItemsAsync(int customerId)
        {
            var list = await _accounts.GetAccountsForCustomerAsync(customerId);

            return list
                .OrderBy(a => a.AccountNumber)
                .Select(a => new SelectListItem
                {
                    Text = $"{a.AccountNumber} : {(a.AccountType == AccountType.Savings ? "Savings" : "Checking")} - {a.Balance:C}",
                    Value = a.AccountNumber.ToString()
                })
                .ToList();
        }




        // --- DEPOSIT FLOW ---

        //Step 1 (GET): render the deposit form...
        [HttpGet]
        public async Task<IActionResult> Deposit()
        {
            //if somehow we lost the session, send them to login....
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //build view model with the accounts dropdown...
            var vm = new DepositVm { Accounts = await LoadAccountItemsAsync(customerId.Value) };

            //no accounts? Then they can’t deposit. Nudge them back home...
            if (vm.Accounts.Count == 0)
            {
                TempData["Flash"] = "You have no accounts.";
                return RedirectToAction("Index", "Home");
            }

            //preselect the first account to reduce clicks...
            vm.AccountNumber = int.Parse(vm.Accounts.First().Value);
            return View(vm);
        }

        //Step 2 (POST): user submits amount, we validate and show a confirm screen...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deposit(DepositVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //refill the dropdown (always repopulate on POST)...
            vm.Accounts = await LoadAccountItemsAsync(customerId.Value);

            //if client side validation failed, just redisplay the form...
            if (!ModelState.IsValid) return View(vm);

            //double check the selected account belongs to this user...
            var list = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            var acc = list.SingleOrDefault(a => a.AccountNumber == vm.AccountNumber);
            if (acc is null)
            {
                ModelState.AddModelError("", "Account not found or does not belong to you.");
                return View(vm);
            }

            //compute what the balance will be after deposit, and show a confirmation page...
            vm.CurrentBalance = acc.Balance;
            vm.ProjectedBalance = acc.Balance + vm.Amount;
            return View("ConfirmDeposit", vm);
        }




        //--- WITHDRAW FLOW ---

        // Step 1(GET): render the withdraw form...
        [HttpGet]
        public async Task<IActionResult> Withdraw()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            var vm = new WithdrawVm { Accounts = await LoadAccountItemsAsync(customerId.Value) };

            if (vm.Accounts.Count == 0)
            {
                TempData["Flash"] = "You have no accounts.";
                return RedirectToAction("Index", "Home");
            }

            vm.AccountNumber = int.Parse(vm.Accounts.First().Value);
            return View(vm);
        }

        //step 2 (POST): user submits amount, validate and show confirm screen.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(WithdrawVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            vm.Accounts = await LoadAccountItemsAsync(customerId.Value);
            if (!ModelState.IsValid) return View(vm);

            var list = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            var acc = list.SingleOrDefault(a => a.AccountNumber == vm.AccountNumber);
            if (acc is null)
            {
                ModelState.AddModelError("", "Account not found or does not belong to you.");
                return View(vm);
            }

            //show what the balance will be after withdrawing, then confirm...
            vm.CurrentBalance = acc.Balance;
            vm.ProjectedBalance = acc.Balance - vm.Amount;
            return View("ConfirmWithdraw", vm);
        }

        //step 3 (POST): user confirms we actually perform the withdrawal...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmWithdraw(WithdrawVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            // ensure the account still belongs to them.
            var list = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            if (list.All(a => a.AccountNumber != vm.AccountNumber))
            {
                TempData["Flash"] = "Account not found or does not belong to you.";
                return RedirectToAction("Withdraw");
            }

            try
            {
                //hand off the actual money movement to the transaction service...
                var result = await _tx.WithdrawAsync(new WithdrawRequest
                {
                    CustomerID = customerId.Value,
                    AccountNumber = vm.AccountNumber,
                    Amount = vm.Amount,
                    Comment = vm.Comment
                });

                //success message and bounce to home...
                TempData["Flash"] = $"Withdrew {vm.Amount:C} from account {vm.AccountNumber}. New balance: {result.NewBalance:C}.";
                return RedirectToAction("Index", "Home");
            }
            catch (InvalidOperationException ex)
            {
                //business rule failed (e.g., insufficient funds)... show the message and send back...
                TempData["Flash"] = ex.Message;
                return RedirectToAction("Withdraw");
            }
        }




        // --- TRANSFER FLOW ---

        //step 1 (GET): render the transfer form...
        [HttpGet]
        public async Task<IActionResult> Transfer()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            var accounts = await LoadAccountItemsAsync(customerId.Value);
            if (accounts.Count < 1)
            {
                TempData["Flash"] = "You need at least one account to make a transfer.";
                return RedirectToAction("Index", "Home");
            }

            return View(new TransferVm { Accounts = accounts });
        }

        //step 2 (POST): validate inputs and show the confirm page with before/after balances...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer(TransferVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //always repopulate dropdowns.
            vm.Accounts = await LoadAccountItemsAsync(customerId.Value);
            if (!ModelState.IsValid) return View(vm);

            //check the "from" account is theirs.
            var myList = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            var fromAcc = myList.SingleOrDefault(a => a.AccountNumber == vm.FromAccountNumber!.Value);
            if (fromAcc is null)
            {
                ModelState.AddModelError("", "Invalid source account.");
                return View(vm);
            }

            //don’t allow transferring to the same account...
            if (vm.FromAccountNumber == vm.ToAccountNumber)
            {
                ModelState.AddModelError("", "Source and destination accounts must be different.");
                return View(vm);
            }

            //if transferring within their own accounts, the destination must also be theirs...
            var toAccMine = vm.ToOther ? null
                                       : myList.SingleOrDefault(a => a.AccountNumber == vm.ToAccountNumber!.Value);
            if (!vm.ToOther && toAccMine is null)
            {
                ModelState.AddModelError("", "Invalid destination account.");
                return View(vm);
            }

            //compute before/after balances so the confirm page is informative...
            vm.FromCurrentBalance = fromAcc.Balance;
            vm.FromProjectedBalance = fromAcc.Balance - vm.Amount;

            if (toAccMine is not null)
            {
                vm.ToCurrentBalance = toAccMine.Balance;
                vm.ToProjectedBalance = toAccMine.Balance + vm.Amount;
            }
            else
            {
                //for transfers to "other" (someone else’s account), we can’t show their balance...(assignment one fix)
                vm.ToCurrentBalance = null;
                vm.ToProjectedBalance = null;
            }

            return View("ConfirmTransfer", vm);
        }

        //step 3 (POST): user confirms, we now actually perform the transfer...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmTransfer(TransferVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //double check they didn’t try same-to-same in a new post...
            if (vm.FromAccountNumber == vm.ToAccountNumber)
            {
                TempData["Flash"] = "Source and destination accounts must be different.";
                return RedirectToAction("Transfer");
            }

            //ewnsure the source account is theirs at the moment of confirm...
            var myList = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            if (!myList.Any(a => a.AccountNumber == vm.FromAccountNumber!.Value))
            {
                TempData["Flash"] = "Source account not found or does not belong to you.";
                return RedirectToAction("Transfer");
            }

            try
            {
                //execute the transfer via the transaction service....
                var result = await _tx.TransferAsync(new TransferRequest
                {
                    CustomerID = customerId.Value,
                    SourceAccountNumber = vm.FromAccountNumber!.Value,
                    DestinationAccountNumber = vm.ToAccountNumber!.Value,
                    Amount = vm.Amount,
                    Comment = vm.Comment
                });

                //friendly success message with the new source balance....
                TempData["Flash"] =
                    $"Transferred {vm.Amount:C} from {vm.FromAccountNumber} to {vm.ToAccountNumber}. " +
                    $"New balance for {result.Source.AccountNumber}: {result.Source.NewBalance:C}.";

                return RedirectToAction("Index", "Home");
            }
            catch (InvalidOperationException ex)
            {
                //any business rule failure (limits, min balances, etc.) surfaces here...
                TempData["Flash"] = ex.Message;
                return RedirectToAction("Transfer");
            }
        }






        //--- DEPOSIT CONFIRM ---

        //final step for deposit: actually do the deposit...
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmDeposit(DepositVm vm)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId is null) return RedirectToAction("Login", "Auth");

            //make sure the chosen account still belongs to them...
            var list = await _accounts.GetAccountsForCustomerAsync(customerId.Value);
            if (list.All(a => a.AccountNumber != vm.AccountNumber))
            {
                TempData["Flash"] = "Account not found or does not belong to you.";
                return RedirectToAction("Deposit");
            }

            //sanity check: no zero/negative deposits....
            if (vm.Amount <= 0m)
            {
                TempData["Flash"] = "Amount must be greater than zero.";
                return RedirectToAction("Deposit");
            }

            try
            {
                //perform the deposit via the transaction service...
                var result = await _tx.DepositAsync(new DepositRequest
                {
                    CustomerID = customerId.Value,
                    AccountNumber = vm.AccountNumber,
                    Amount = vm.Amount,
                    Comment = vm.Comment
                });

                TempData["Flash"] = $"Deposited {vm.Amount:C} to account {vm.AccountNumber}. New balance: {result.NewBalance:C}.";
                return RedirectToAction("Index", "Home");
            }
            catch (InvalidOperationException ex)
            {
                //business rule failed (e.g., max amount per txn, etc.)..
                TempData["Flash"] = ex.Message;
                return RedirectToAction("Deposit");
            }
        }
    }
}
