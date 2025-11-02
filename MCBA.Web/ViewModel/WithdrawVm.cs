namespace MCBA.Web.ViewModel;

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

//withdraw form + confirmation data...
public class WithdrawVm
{
    [Required(ErrorMessage = "Please choose an account.")]
    [Range(1000, 99999999, ErrorMessage = "Invalid account number.")]
    public int AccountNumber { get; set; }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "Amount must be at least 0.01.")]
    public decimal Amount { get; set; }

    [StringLength(30, ErrorMessage = "Comment must be 30 characters or fewer.")]
    public string? Comment { get; set; }

    //account dropdown options...
    public List<SelectListItem> Accounts { get; set; } = new();

    //used to display current/projected balances before confirm...
    public decimal? CurrentBalance { get; set; }
    public decimal? ProjectedBalance { get; set; }
}






