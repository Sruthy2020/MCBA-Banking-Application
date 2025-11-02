using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//account entity: bank account owned by a customer...
public class Account
{
    [Key] //pk is accountnumber...
    public int AccountNumber { get; set; }

    [Required]
    [Column(TypeName = "char(1)")] //store as single char: 'S' savings, 'C' checking...
    public string AccountType { get; set; } = "S";

    [Required]
    [Column(TypeName = "money")] //sql money type to match domain...
    public decimal Balance { get; set; }

    [Required, ForeignKey(nameof(Customer))] //who owns this account...
    public int CustomerID { get; set; }

    public Customer? Customer { get; set; } //nav back to owner...

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>(); //ledger entries...
}
