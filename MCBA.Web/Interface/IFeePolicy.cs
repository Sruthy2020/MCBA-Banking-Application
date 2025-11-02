namespace MCBA.Web.Interface;

// describes how a fee is calculated and whether the action consumes a free transaction..
public interface IFeePolicy
{
    // returns the fee amount for a given transaction amount..
    decimal CalculateFee(decimal amount);

    // indicates if this operation counts toward the free-transaction quota..
    bool ConsumesFreeTransaction { get; }
}
