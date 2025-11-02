namespace MCBA.Web.ViewModel;

using System.ComponentModel.DataAnnotations;

//login form (strict 8-digit id + password)...
public class LoginVm
{
    [Required(ErrorMessage = "Login ID is required.")]
    [Display(Name = "Login ID")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "Login ID must be exactly 8 digits.")]
    public string LoginID { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
