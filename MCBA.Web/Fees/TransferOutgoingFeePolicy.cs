namespace MCBA.Web.Fees;
using MCBA.Web.Interface;

// outgoing transfer is treated like a paid transaction after freebies are used..
public sealed class TransferOutgoingFeePolicy : IFeePolicy
{
    // returns the fixed outgoing transfer fee when applicable..
    public decimal CalculateFee(decimal amount) => 0.05m;

    // outgoing transfer consumes a free transaction..
    public bool ConsumesFreeTransaction => true;
}
