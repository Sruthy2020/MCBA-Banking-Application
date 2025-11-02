using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//login credentials mapping to a customer...
public class Login
{
    [Key]
    [Column(TypeName = "char(8)")] //exactly 8 digits (enforced by constraint)...
    public string LoginID { get; set; } = "";

    [Required, ForeignKey(nameof(Customer))] //links to customer...
    public int CustomerID { get; set; }

    public Customer? Customer { get; set; }

    [Required]
    [Column(TypeName = "char(94)")] //hash length fixed by library choice...
    public string PasswordHash { get; set; } = "";
}