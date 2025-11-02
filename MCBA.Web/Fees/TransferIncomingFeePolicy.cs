namespace MCBA.Web.Fees;
using MCBA.Web.Interface;

// incoming transfer is free and does not count toward the free-transaction quota..
public sealed class TransferIncomingFeePolicy : IFeePolicy
{
    // returns zero because incoming transfers are free..
    public decimal CalculateFee(decimal amount) => 0m;

    // incoming transfer does not use up a free transaction..
    public bool ConsumesFreeTransaction => false;
}
