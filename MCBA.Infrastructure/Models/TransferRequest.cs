namespace MCBA.Infrastructure.Models;

using System.ComponentModel.DataAnnotations;

public class TransferRequest
{
    // source must belong to this customer
    [Range(1000, 9999, ErrorMessage = "CustomerID must be a 4-digit number.")]
    public int CustomerID
    {
        get; set;
    }

    [Range(1000, 9999, ErrorMessage = "Source account must be 4 digits.")]
    public int SourceAccountNumber
    {
        get; set;
    }

    [Range(1000, 9999, ErrorMessage = "Destination account must be 4 digits.")]
    public int DestinationAccountNumber
    {
        get; set;
    }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be at least 0.01.")]
    public decimal Amount
    {
        get; set;
    }

    [StringLength(30)]
    public string? Comment
    {
        get; set;
    }
}
