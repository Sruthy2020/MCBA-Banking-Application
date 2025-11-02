namespace MCBA.Infrastructure.Models;

using System;
using System.ComponentModel.DataAnnotations;

// a flat row shaped exactly like statement output and export requires..
public class StatementRow
{
    public int TransactionID
    {
        get; set;
    }

    // 'D', 'W', 'T', or 'S'..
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

    // null for non transfer and non service charge cases..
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

    // optional free text comment..
    [StringLength(30)]
    public string? Comment
    {
        get; set;
    }

    // stored in utc as required..
    [DataType(DataType.DateTime)]
    public DateTime TransactionTimeUtc
    {
        get; set;
    }
}
