using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCBA.Infrastructure.Entities;

//payee details used by bill pay...
public class Payee
{
    [Key] //pk...
    public int PayeeID { get; set; }

    [Required, Column(TypeName = "nvarchar(50)")]
    public string Name { get; set; } = "";

    [Required, Column(TypeName = "nvarchar(50)")]
    public string Address { get; set; } = "";

    [Required, Column(TypeName = "nvarchar(40)")]
    public string City { get; set; } = "";

    [Required, Column(TypeName = "nvarchar(3)")] //VIC/NSW/etc...
    public string State { get; set; } = "";

    [Required, Column(TypeName = "nvarchar(4)")] //4-digit...
    public string Postcode { get; set; } = "";

    [Required, Column(TypeName = "nvarchar(14)")] //(0X) XXXX XXXX...
    public string Phone { get; set; } = "";

    public ICollection<BillPay> BillPays { get; set; } = new List<BillPay>(); //scheduled payments...
}