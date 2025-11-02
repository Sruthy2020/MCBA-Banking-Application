namespace MCBA.Infrastructure.Models;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

//customer data transfer object used across layers...
public class CustomerDto
{
    [Range(1000, 9999, ErrorMessage = "CustomerID must be a 4-digit number.")]
    public int CustomerID { get; set; }

    [Required, StringLength(50)]
    public required string Name { get; set; }

    [StringLength(11)]
    [RegularExpression(@"^\d{3} \d{3} \d{3}$", ErrorMessage = "TFN must be in the format XXX XXX XXX.")]
    public string? TFN { get; set; }

    [StringLength(50)]
    public string? Address { get; set; }

    [StringLength(40)]
    public string? City { get; set; }

    [StringLength(3)]
    [RegularExpression(@"^(ACT|NSW|NT|QLD|SA|TAS|VIC|WA)$", ErrorMessage = "State must be a valid Australian state abbreviation (e.g., VIC, NSW, ACT).")]
    public string? State { get; set; }

    [RegularExpression(@"^\d{4}$", ErrorMessage = "Postcode must be 4 digits.")]
    public string? PostCode { get; set; } //note: dto uses PostCode (entity uses Postcode)...

    [StringLength(12)]
    [RegularExpression(@"^04\d{2} \d{3} \d{3}$", ErrorMessage = "Mobile must be in the format 04XX XXX XXX.")]
    public string? Mobile { get; set; }

    [Required]
    public List<AccountDto> Accounts { get; set; } = new(); //owned accounts...

    public LoginDto? Login { get; set; } //optional login data...
}
