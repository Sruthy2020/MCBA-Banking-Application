namespace MCBA.Web.Fees;
using MCBA.Web.Interface;

// factory centralizes how the correct fee policy is chosen for each operation..
public static class FeePolicyFactory
{
    // returns the policy for deposit operations..
    public static IFeePolicy ForDeposit() => new DepositFeePolicy();

    // returns the policy for withdraw operations..
    public static IFeePolicy ForWithdraw() => new WithdrawFeePolicy();

    // returns the policy used when money leaves the source account in a transfer..
    public static IFeePolicy ForTransferOutgoing() => new TransferOutgoingFeePolicy();

    // returns the policy used when money arrives at the destination account in a transfer..
    public static IFeePolicy ForTransferIncoming() => new TransferIncomingFeePolicy();
}
