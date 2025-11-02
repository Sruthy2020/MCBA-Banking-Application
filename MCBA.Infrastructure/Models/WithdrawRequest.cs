namespace MCBA.Infrastructure.Models;

using System.ComponentModel.DataAnnotations;

//request payload for withdraw operations...
public class WithdrawRequest
{
    [Range(1000, 9999, ErrorMessage = "CustomerID must be a 4-digit number.")]
    public int CustomerID { get; set; }

    [Range(1000, 9999, ErrorMessage = "Account number must be a 4-digit number.")]
    public int AccountNumber { get; set; }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be at least 0.01.")]
    public decimal Amount { get; set; }

    [StringLength(30, ErrorMessage = "Comment must be 30 characters or fewer.")]
    public string? Comment { get; set; } //optional note...
}