namespace MCBA.Infrastructure.Models;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public class AccountDto
{
    // four digit account number..
    [Range(1000, 9999, ErrorMessage = "Account number must be a 4-digit number.")]
    public int AccountNumber
    {
        get;
        set;
    }

    // savings or checking..
    [Required]
    public AccountType AccountType
    {
        get;
        set;
    }

    // current balance for this account..
    [Range(typeof(decimal), "0", "79228162514264337593543950335",
            ErrorMessage = "Balance cannot be negative.")]
    public decimal Balance
    {
        get;
        set;
    }

    // four digit owner id..
    [Range(1000, 9999, ErrorMessage = "CustomerID must be a 4-digit number.")]
    public int CustomerID
    {
        get;
        set;
    }

    // recent transactions for convenience when needed..
    [Required]
    public List<TransactionDto> Transactions
    {
        get;
        set;
    } = new();

    // friendly label used by the ui..
    public string AccountTypeName => AccountType switch
    {
        AccountType.Savings => "Savings",
        AccountType.Checking => "Checking",
        _ => "Unknown"
    };
}
