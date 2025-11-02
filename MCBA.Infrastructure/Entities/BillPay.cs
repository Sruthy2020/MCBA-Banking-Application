using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//scheduled bill payment record...
public class BillPay
{
    [Key] //pk...
    public int BillPayID { get; set; }

    [Required, ForeignKey(nameof(Account))] //which account to debit...
    public int AccountNumber { get; set; }
    public Account? Account { get; set; }

    [Required, ForeignKey(nameof(Payee))] //who gets paid...
    public int PayeeID { get; set; }
    public Payee? Payee { get; set; }

    [Required, Column(TypeName = "money")] //amount to pay...
    public decimal Amount { get; set; }

    [Required, Column(TypeName = "datetime2")] //when to attempt (utc)...
    public DateTime ScheduleTimeUtc { get; set; }

    [Required, Column(TypeName = "char(1)")] //O=one-off, M=monthly...
    public char Period { get; set; } = 'O';

    [Required, Column(TypeName = "char(1)")] //P=pending,F=failed,C=cancelled,S=settled,B=blocked...
    public char Status { get; set; } = 'P';

    [Column(TypeName = "datetime2")] //last attempt timestamp...
    public DateTime? LastAttemptUtc { get; set; }

    [Column(TypeName = "nvarchar(200)")] //why it failed (if it did)...
    public string? Error { get; set; }
}
