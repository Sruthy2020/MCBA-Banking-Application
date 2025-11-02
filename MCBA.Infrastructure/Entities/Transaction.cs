using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//single ledger transaction (deposit/withdraw/transfer/service/billpay)...
public class Transaction
{
    [Key] //pk...
    public int TransactionID { get; set; }

    [Required]
    [Column(TypeName = "char(1)")] //D/W/T/S/B...
    public char TransactionType { get; set; }

    [Required]
    [ForeignKey(nameof(Account))] //source account...
    public int AccountNumber { get; set; }
    public Account? Account { get; set; }

    [ForeignKey(nameof(DestinationAccount))] //optional dest for transfers...
    public int? DestinationAccountNumber { get; set; }
    public Account? DestinationAccount { get; set; }

    [Required]
    [Column(TypeName = "money")] //absolute amount (sign inferred by type)...
    public decimal Amount { get; set; }

    [Column(TypeName = "nvarchar(30)")] //short note...
    public string? Comment { get; set; }

    [Required]
    [Column(TypeName = "datetime2")] //utc timestamp...
    public DateTime TransactionTimeUtc { get; set; }
}