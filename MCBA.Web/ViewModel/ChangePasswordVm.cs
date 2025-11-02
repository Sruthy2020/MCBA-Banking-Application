using System.ComponentModel.DataAnnotations;

namespace MCBA.Web.ViewModel
{
    //change password form inputs + validation...
    public class ChangePasswordVm
    {
        [Required, DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = "";

        [Required, DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "New password must be at least 8 characters.")]
        [Display(Name = "New password")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
            ErrorMessage = "New password must have at least one letter and one number.")]
        public string NewPassword { get; set; } = "";

        [Required, DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("NewPassword", ErrorMessage = "New passwords do not match.")]
        public string ConfirmNewPassword { get; set; } = "";
    }
}
