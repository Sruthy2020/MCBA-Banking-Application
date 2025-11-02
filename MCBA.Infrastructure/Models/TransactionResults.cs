namespace MCBA.Infrastructure.Models;

using System.ComponentModel.DataAnnotations;

// result after a single account operation..
public class TransactionResult
{
    [Range(1000, 9999, ErrorMessage = "Account number must be a 4-digit number.")]
    public int AccountNumber
    {
        get; set;
    }

    // balance after all changes and fees
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal NewBalance
    {
        get; set;
    }

    // the main transaction record (d, w or t)
    [Required]
    public TransactionDto Transaction
    {
        get; set;
    } = default!;

    // service charge record when applicable, else null
    public TransactionDto? ServiceCharge
    {
        get; set;
    }
}
