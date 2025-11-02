using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Mapping;
using MCBA.Infrastructure.Models;
using MCBA.Web.Fees;
using MCBA.Web.Interface;

namespace MCBA.Web.Services
{
    //handles deposit/withdraw/transfer with fee rules + safety checks...
    public class TransactionService : ITransactionService
    {
        private readonly MCBADbContext _db;
        private const int FreeChargeable = 2; //free transactions before fee kicks in

        public TransactionService(MCBADbContext db) => _db = db;

        //min allowed balance per account type (checking allows overdraft)...
        private static decimal MinAllowed(string? accountType)
            => string.Equals(accountType, "C", StringComparison.OrdinalIgnoreCase) ? -500m : 0m;

        //deposit money into your own account...
        public async Task<TransactionResult> DepositAsync(DepositRequest request)
        {
            //basic guard...
            if (request.Amount <= 0) throw new ArgumentOutOfRangeException(nameof(request.Amount));

            //wrap in db transaction for atomicity...
            using var tx = await _db.Database.BeginTransactionAsync();

            //ensure the account exists and is owned by the caller...
            var acct = await _db.Accounts.SingleOrDefaultAsync(a =>
                a.AccountNumber == request.AccountNumber && a.CustomerID == request.CustomerID);
            if (acct is null) throw new InvalidOperationException("Account not found or not owned by customer.");

            //apply the deposit...
            acct.Balance += request.Amount;

            //record the ledger entry...
            var t = new Transaction
            {
                TransactionType = 'D',
                AccountNumber = acct.AccountNumber,
                Amount = request.Amount,
                Comment = request.Comment,
                TransactionTimeUtc = DateTime.UtcNow
            };
            _db.Transactions.Add(t);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            //return a concise result for the ui...
            return new TransactionResult
            {
                AccountNumber = acct.AccountNumber,
                NewBalance = acct.Balance,
                Transaction = t.ToDto()
            };
        }

        //withdraw money (may incur fee after free threshold; respects min balance rules)...
        public async Task<TransactionResult> WithdrawAsync(WithdrawRequest request)
        {
            if (request.Amount <= 0) throw new ArgumentOutOfRangeException(nameof(request.Amount));

            using var tx = await _db.Database.BeginTransactionAsync();

            //verify ownership...
            var acct = await _db.Accounts.SingleOrDefaultAsync(a =>
                a.AccountNumber == request.AccountNumber && a.CustomerID == request.CustomerID);
            if (acct is null) throw new InvalidOperationException("Account not found or not owned by customer.");

            //figure out if we charge a fee for this withdrawal...
            var feePolicy = FeePolicyFactory.ForWithdraw();
            var fee = await ShouldChargeFeeAsync(acct.AccountNumber, feePolicy)
                ? feePolicy.CalculateFee(request.Amount)
                : 0m;

            //respect overdraft/min thresholds...
            var min = MinAllowed(acct.AccountType);
            var newBalance = acct.Balance - (request.Amount + fee);
            if (newBalance < min)
                throw new InvalidOperationException(
                    $"Insufficient funds. Minimum allowed for {(acct.AccountType == "C" ? "Checking" : "Savings")} is {min:C}.");

            //apply withdrawal...
            acct.Balance -= request.Amount;
            var tMain = new Transaction
            {
                TransactionType = 'W',
                AccountNumber = acct.AccountNumber,
                Amount = request.Amount,
                Comment = request.Comment,
                TransactionTimeUtc = DateTime.UtcNow
            };
            _db.Transactions.Add(tMain);

            //apply fee as a separate service charge txn if applicable...
            if (fee > 0)
            {
                acct.Balance -= fee;
                _db.Transactions.Add(new Transaction
                {
                    TransactionType = 'S',
                    AccountNumber = acct.AccountNumber,
                    Amount = fee,
                    Comment = "Service charge (withdrawal)",
                    TransactionTimeUtc = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new TransactionResult
            {
                AccountNumber = acct.AccountNumber,
                NewBalance = acct.Balance,
                Transaction = tMain.ToDto()
            };
        }

        //transfer between accounts (outgoing may incur fee; checks ownership + min balance)...
        public async Task<TransferResult> TransferAsync(TransferRequest request)
        {
            if (request.Amount <= 0) throw new ArgumentOutOfRangeException(nameof(request.Amount));
            if (request.SourceAccountNumber == request.DestinationAccountNumber)
                throw new InvalidOperationException("Source and destination cannot be the same.");

            using var tx = await _db.Database.BeginTransactionAsync();

            //source must belong to the caller...
            var src = await _db.Accounts.SingleOrDefaultAsync(a =>
                a.AccountNumber == request.SourceAccountNumber && a.CustomerID == request.CustomerID);
            if (src is null) throw new InvalidOperationException("Source account not found or not owned by customer.");

            //destination may be anyone’s valid account...
            var dest = await _db.Accounts.SingleOrDefaultAsync(a =>
                a.AccountNumber == request.DestinationAccountNumber);
            if (dest is null) throw new InvalidOperationException("Destination account not found.");

            //fee on outgoing transfers after free threshold...
            var outPolicy = FeePolicyFactory.ForTransferOutgoing();
            var outFee = await ShouldChargeFeeAsync(src.AccountNumber, outPolicy)
                ? outPolicy.CalculateFee(request.Amount)
                : 0m;

            //ensure we won’t breach min/overdraft...
            var min = MinAllowed(src.AccountType);
            var newSrcBalance = src.Balance - (request.Amount + outFee);
            if (newSrcBalance < min)
                throw new InvalidOperationException(
                    $"Insufficient funds. Minimum allowed for {(src.AccountType == "C" ? "Checking" : "Savings")} is {min:C}.");

            //debit source (main transfer txn)...
            src.Balance -= request.Amount;
            var tOut = new Transaction
            {
                TransactionType = 'T',
                AccountNumber = src.AccountNumber,
                DestinationAccountNumber = dest.AccountNumber,
                Amount = request.Amount,
                Comment = request.Comment,
                TransactionTimeUtc = DateTime.UtcNow
            };
            _db.Transactions.Add(tOut);

            //service fee if any...
            if (outFee > 0)
            {
                src.Balance -= outFee;
                _db.Transactions.Add(new Transaction
                {
                    TransactionType = 'S',
                    AccountNumber = src.AccountNumber,
                    Amount = outFee,
                    Comment = "Service charge (transfer)",
                    TransactionTimeUtc = DateTime.UtcNow
                });
            }

            //credit destination (mirror txn with no dest number)...
            dest.Balance += request.Amount;
            var tIn = new Transaction
            {
                TransactionType = 'T',
                AccountNumber = dest.AccountNumber,
                DestinationAccountNumber = null,
                Amount = request.Amount,
                Comment = request.Comment,
                TransactionTimeUtc = tOut.TransactionTimeUtc
            };
            _db.Transactions.Add(tIn);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            //bundle both sides for the caller...
            return new TransferResult
            {
                Source = new TransactionResult
                {
                    AccountNumber = src.AccountNumber,
                    NewBalance = src.Balance,
                    Transaction = tOut.ToDto()
                },
                Destination = new TransactionResult
                {
                    AccountNumber = dest.AccountNumber,
                    NewBalance = dest.Balance,
                    Transaction = tIn.ToDto()
                }
            };
        }

        //decide if the next txn should consume free quota or charge a fee...
        private async Task<bool> ShouldChargeFeeAsync(int accountNumber, IFeePolicy policy)
        {
            //if this policy doesn’t consume the free pool, we never charge here...
            if (!policy.ConsumesFreeTransaction) return false;

            //count previous chargeable txns (withdrawals + outgoing transfers)...
            var withdrawCount = await _db.Transactions.AsNoTracking()
                .Where(t => t.AccountNumber == accountNumber
                         && t.TransactionType == 'W')
                .CountAsync();

            var outgoingTransferCount = await _db.Transactions.AsNoTracking()
                .Where(t => t.AccountNumber == accountNumber
                         && t.TransactionType == 'T'
                         && t.DestinationAccountNumber != null)
                .CountAsync();

            var used = withdrawCount + outgoingTransferCount;

            //fee applies once free quota is used up...
            return used >= FreeChargeable;
        }
    }
}
