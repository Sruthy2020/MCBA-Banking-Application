namespace MCBA.Web.Fees;
using MCBA.Web.Interface;

// deposit never has a fee and does not consume the free-transaction quota..
public sealed class DepositFeePolicy : IFeePolicy
{
    // returns zero because deposits are free by business rules..
    public decimal CalculateFee(decimal amount) => 0m;

    // deposit does not use up a free transaction..
    public bool ConsumesFreeTransaction => false;
}
