using System.ComponentModel.DataAnnotations;

namespace MCBA.Admin.Web.Models;

//dto used for sending update requests to the admin api...
public sealed class PayeeUpdateDto
{
    [Required, StringLength(50)]
    public string Name { get; set; } = ""; //name required...

    [StringLength(100)]
    public string? Address { get; set; } //optional...

    [StringLength(50)]
    public string? City { get; set; } //optional...

    [RegularExpression(@"^(ACT|NSW|NT|QLD|SA|TAS|VIC|WA)$")]
    public string? State { get; set; } //optional, must match known state codes...

    [Required, RegularExpression(@"^\d{4}$")]
    public string Postcode { get; set; } = ""; //must be 4 digits...

    [RegularExpression(@"^\+?\d[\d\s\-\(\)]{6,}$")]
    public string? Phone { get; set; } //looser pattern for updates...
}
