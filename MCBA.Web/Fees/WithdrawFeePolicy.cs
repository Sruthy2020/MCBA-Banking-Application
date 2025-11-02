namespace MCBA.Web.Fees;
using MCBA.Web.Interface;

// withdraw may incur a small service charge after the two free transactions are used..
public sealed class WithdrawFeePolicy : IFeePolicy
{
    // returns the fixed withdraw fee when applicable..
    public decimal CalculateFee(decimal amount) => 0.01m;

    // withdraw counts toward the free-transaction quota..
    public bool ConsumesFreeTransaction => true;
}
