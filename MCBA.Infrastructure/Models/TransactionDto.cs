namespace MCBA.Infrastructure.Models;

using System;
using System.ComponentModel.DataAnnotations;

// a richer transaction dto used inside services and ui..
public class TransactionDto
{
    public int TransactionID
    {
        get; set;
    }

    // 'D' deposit, 'W' withdraw, 'T' transfer, 'S' service charge..
    [RegularExpression(@"^[DWTBS]$", ErrorMessage = "TransactionType must be one of D, W, T, B, or S.")]
    public char TransactionType
    {
        get; set;
    }

    [Range(1000, 9999, ErrorMessage = "Account number must be a 4-digit number.")]
    public int AccountNumber
    {
        get; set;
    }

    [Range(1000, 9999, ErrorMessage = "Destination account must be 4 digits.")]
    public int? DestinationAccountNumber
    {
        get; set;
    }

    [Range(typeof(decimal), "0.00", "79228162514264337593543950335")]
    public decimal Amount
    {
        get; set;
    }

    [StringLength(30)]
    // optional free text comment..
    public string? Comment
    {
        get; set;
    }

    // stored in utc as required
    [DataType(DataType.DateTime)]
    public DateTime TransactionTimeUtc
    {
        get; set;
    }

    // convenience: display time in local tz..
    public DateTime LocalTime => TransactionTimeUtc.ToLocalTime();

    // convenience: friendly type name for the table..
    public string TypeName => TransactionType switch
    {
        'D' => "Deposit",
        'W' => "Withdraw",
        'T' => "Transfer",
        'S' => "Service charge",
        _ => "Unknown"
    };
}
