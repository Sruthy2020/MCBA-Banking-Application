namespace MCBA.Web.ViewModel;

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

//deposit form + confirm page data...
public class DepositVm
{
    [Required(ErrorMessage = "Please choose an account.")]
    [Display(Name = "Account")]
    public int AccountNumber { get; set; }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "Amount must be at least 0.01.")]
    public decimal Amount { get; set; }

    [StringLength(30)]
    public string? Comment { get; set; }

    //dropdown options...
    public List<SelectListItem> Accounts { get; set; } = new();

    //used to show “before/after” on confirmation...
    public decimal? CurrentBalance { get; set; }
    public decimal? ProjectedBalance { get; set; }
}
