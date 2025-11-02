using System.ComponentModel.DataAnnotations;

namespace MCBA.Admin.Web.Models;

//vm for editing payee details in the admin ui...
public sealed class PayeeEditVm
{
    public int PayeeID { get; set; } //id of the payee being edited...

    [Required, StringLength(50)]
    public string Name { get; set; } = ""; //payee name...

    [StringLength(100)]
    public string? Address { get; set; } //optional street address...

    [StringLength(50)]
    public string? City { get; set; } //optional city...

    [Required, RegularExpression("ACT|NSW|NT|QLD|SA|TAS|VIC|WA",
    ErrorMessage = "Use an Australian state code (e.g. VIC).")]
    public string State { get; set; } = ""; //state code...

    [Required, RegularExpression(@"^\d{4}$",
    ErrorMessage = "Postcode must be 4 digits.")]
    public string Postcode { get; set; } = ""; //postcode must be 4 digits...

    [Required, StringLength(14)]
    [RegularExpression(@"^\(0\d\) \d{4} \d{4}$",
    ErrorMessage = "Phone must be in the format (0X) XXXX XXXX.")]
    public string Phone { get; set; } = ""; //strict australian phone format...
}
