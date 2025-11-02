using System.Threading.Tasks;
using MCBA.Infrastructure.Models;

namespace MCBA.Web.Interface;

// coordinates deposits, withdrawals and transfers with fee policy and account rules..
public interface ITransactionService
{
    // dto-first overloads (useful for web or api layers)..
    Task<TransactionResult> DepositAsync(DepositRequest request);
    Task<TransactionResult> WithdrawAsync(WithdrawRequest request);
    Task<TransferResult>    TransferAsync(TransferRequest request);
}
