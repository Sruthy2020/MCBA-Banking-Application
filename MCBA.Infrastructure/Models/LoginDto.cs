namespace MCBA.Infrastructure.Models;

using System.ComponentModel.DataAnnotations;

// stores login credential info (login id and hashed password)
public class LoginDto
{
    // exactly 8 digits per the spec
    [Required, RegularExpression(@"^\d{8}$", ErrorMessage = "LoginID must be exactly 8 digits.")]
    public string LoginID
    {
        get;
        set;
    } = default!;

    // links back to the owning customer
    [Range(1000, 9999, ErrorMessage = "CustomerID must be a 4-digit number.")]
    public int CustomerID
    {
        get;
        set;
    }

    // password hash stored in the database
    [Required, StringLength(94, ErrorMessage = "Password hash looks invalid/too long.")]
    public string PasswordHash
    {
        get;
        set;
    } = default!;
}
