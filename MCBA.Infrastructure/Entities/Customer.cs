using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//customer profile details...
public class Customer
{
    [Key] //pk...
    public int CustomerID { get; set; }

    //map as nvarchar(50) not null...
    [Required, Column(TypeName = "nvarchar(50)")]
    public string Name { get; set; } = "";

    [Column(TypeName = "nvarchar(11)")] //formatted like "123 456 789"...
    public string? TFN { get; set; }

    [Column(TypeName = "nvarchar(50)")]
    public string? Address { get; set; }

    [Column(TypeName = "nvarchar(40)")]
    public string? City { get; set; }

    [Column(TypeName = "nvarchar(3)")] //ACT, VIC, etc...
    public string? State { get; set; }

    [Column(TypeName = "nvarchar(4)")] //4-digit...
    public string? Postcode { get; set; }

    [Column(TypeName = "nvarchar(12)")] //mobile with spaces per vm...
    public string? Mobile { get; set; }

    public ICollection<Account> Accounts { get; set; } = new List<Account>(); //owned accounts...
}